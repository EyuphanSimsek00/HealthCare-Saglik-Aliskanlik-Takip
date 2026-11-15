using HealthCare.Core.Data;
using HealthCare.Core.Models;

namespace HealthCare.Core.Services;

/// <summary>
/// Kayıt işlemleri. Yeni kayıt yalnızca bugüne eklenir; geçmiş kayıt düzeltilebilir ama günü değiştirilemez.
/// </summary>
public class EntryService(HealthCareDatabase db, TimeProvider? time = null)
{
    private const char ListSeparator = ';';

    private readonly TimeProvider _time = time ?? TimeProvider.System;

    public Task<Entry> GetEntryAsync(int id) => db.Connection.GetAsync<Entry>(id);

    /// <summary>Bir kalemin bütün kayıtları, en yeni üstte (kalem geçmişi).</summary>
    public async Task<List<Entry>> GetEntriesForItemAsync(int itemId) =>
        (await db.Connection.Table<Entry>().Where(e => e.TrackItemId == itemId).ToListAsync())
            .OrderByDescending(e => e.Timestamp)
            .ToList();

    /// <summary>Bir günün kayıtları, saate göre sıralı (günün akışı).</summary>
    public Task<List<Entry>> GetEntriesForDateAsync(DateTime date)
    {
        var day = date.Date;
        return db.Connection.Table<Entry>()
            .Where(e => e.Date == day)
            .OrderBy(e => e.Timestamp)
            .ToListAsync();
    }

    /// <summary>
    /// Kalemin değerini şimdiki zamanla kaydeder. Date ve Timestamp saatten atanır;
    /// <paramref name="entry"/> içindeki değerleri yok sayılır.
    /// </summary>
    public async Task<Entry> AddEntryAsync(Entry entry)
    {
        var item = await db.Connection.GetAsync<TrackItem>(entry.TrackItemId);
        if (!item.IsActive)
            throw new RuleViolationException("Pasif kaleme yeni kayıt eklenemez.");

        await ValidateAsync(item, entry, previouslySelected: []);

        var now = _time.GetLocalNow().DateTime;
        entry.Id = 0;
        entry.Timestamp = now;
        entry.Date = now.Date;
        await EnsureNoDuplicateAsync(item, entry);
        await db.Connection.InsertAsync(entry);
        return entry;
    }

    /// <summary>
    /// Ana ekranda "günde bir" ya da periyotlu kalemin bugünkü değerini değiştirir ve kaydı "güncellendi" diye işaretler.
    /// Günde bir kalemde kaydın saati değiştirildiği an olur; kullanıcı son değeri ne zaman girdiğini görsün diye böyle istendi.
    /// Periyotlu kalemde saat değişmez: sabah kaydı akşam güncellenince "Sabah, 21:30" gibi döneminin dışına düşmesin
    /// ve gerçek ölçüm saati kaybolmasın (2026-11-16 kod incelemesi, kullanıcı onayladı).
    /// Kaydı düzelt sayfası bunu kullanmaz: orada saati kullanıcı kendisi seçtiği için <see cref="UpdateEntryAsync"/> çalışır.
    /// </summary>
    /// <exception cref="StaleEntryException">Kayıt silinmiş ya da artık bugünün kaydı değil (ekran gece yarısından önce açıldıysa).</exception>
    public async Task<Entry> ReplaceTodayValueAsync(Entry changed)
    {
        var original = await db.Connection.FindAsync<Entry>(changed.Id)
            ?? throw new StaleEntryException("Bu kayıt artık yok; kartlar yenilendi.");
        var now = _time.GetLocalNow().DateTime;
        if (changed.TrackItemId != original.TrackItemId)
            throw new RuleViolationException("Kaydın kalemi değiştirilemez.");
        if (original.Date != now.Date)
            throw new StaleEntryException("Gün değişti; kartlar yeni güne göre yenilendi. Değeri yeniden girebilirsin.");

        var item = await db.Connection.GetAsync<TrackItem>(original.TrackItemId);
        var previouslySelected = item.MeasureType == MeasureType.List ? ParseListValue(original.TextValue) : [];
        await ValidateAsync(item, changed, previouslySelected);

        changed.Date = original.Date;
        changed.Period = original.Period;
        changed.Timestamp = item.Frequency == Frequency.Periodic ? original.Timestamp : now;
        changed.UpdatedAt = now;
        await EnsureNoDuplicateAsync(item, changed);
        await db.Connection.UpdateAsync(changed);
        return changed;
    }

    /// <summary>
    /// Var olan kaydı düzeltir: değerler, periyot ve aynı gün içinde saat değişebilir.
    /// Kaydın günü ve kalemi değiştirilemez; saat gelecekte olamaz.
    /// </summary>
    public async Task UpdateEntryAsync(Entry changed)
    {
        var original = await db.Connection.GetAsync<Entry>(changed.Id);
        if (changed.TrackItemId != original.TrackItemId)
            throw new RuleViolationException("Kaydın kalemi değiştirilemez.");
        if (changed.Timestamp.Date != original.Date)
            throw new RuleViolationException("Kaydın günü değiştirilemez.");
        if (changed.Timestamp > _time.GetLocalNow().DateTime)
            throw new RuleViolationException("Kaydın saati gelecekte olamaz.");

        var item = await db.Connection.GetAsync<TrackItem>(original.TrackItemId);
        // Sonradan pasife çekilen bir seçenek, onu zaten içeren eski kayıtta kalabilir.
        var previouslySelected = item.MeasureType == MeasureType.List ? ParseListValue(original.TextValue) : [];
        await ValidateAsync(item, changed, previouslySelected);

        changed.Date = original.Date;
        // Kaydı düzelt "güncellendi" işaretine dokunmaz; ana ekranda konmuş işaret burada silinmesin.
        changed.UpdatedAt = original.UpdatedAt;
        await EnsureNoDuplicateAsync(item, changed);
        await db.Connection.UpdateAsync(changed);
    }

    /// <summary>
    /// <paramref name="before"/> gününden önce kaydı olan günler, en yeni üstte (pasif kalemlerin kayıtları dahil).
    /// <paramref name="area"/> boşsa iki alanın kayıtları birlikte sayılır (Geçmiş ekranı böyle gösterir).
    /// </summary>
    public async Task<List<DaySummary>> GetDaySummariesAsync(Area? area, DateTime before)
    {
        var itemIds = (await db.Connection.Table<TrackItem>().ToListAsync())
            .Where(i => area is null || i.Area == area)
            .Select(i => i.Id).ToHashSet();
        var day = before.Date;
        var entries = await db.Connection.Table<Entry>().Where(e => e.Date < day).ToListAsync();
        return entries
            .Where(e => itemIds.Contains(e.TrackItemId))
            .GroupBy(e => e.Date)
            .OrderByDescending(g => g.Key)
            .Select(g => new DaySummary(g.Key, g.Count()))
            .ToList();
    }

    /// <summary>Kaydı kalıcı olarak siler (bugün ya da geçmiş). Kalemler silinmez, yalnızca kayıtlar.</summary>
    public Task DeleteEntryAsync(int id) => db.Connection.DeleteAsync<Entry>(id);

    /// <summary>
    /// Günde bir kalemde günde tek kayıt, periyotlu kalemde her periyot için günde tek kayıt olabilir.
    /// </summary>
    private async Task EnsureNoDuplicateAsync(TrackItem item, Entry entry)
    {
        if (item.Frequency == Frequency.Event)
            return;

        var sameDay = await db.Connection.Table<Entry>()
            .Where(e => e.TrackItemId == item.Id && e.Date == entry.Date && e.Id != entry.Id)
            .ToListAsync();

        if (item.Frequency == Frequency.OncePerDay && sameDay.Count > 0)
            throw new RuleViolationException("Bu kalem için bugün zaten kayıt var; mevcut kaydı düzeltebilirsiniz.");
        if (item.Frequency == Frequency.Periodic && sameDay.Any(e => e.Period == entry.Period))
            throw new RuleViolationException("Bu periyot için bugün zaten kayıt var; mevcut kaydı düzeltebilirsiniz.");
    }

    public static string FormatListValue(IEnumerable<int> optionIds) =>
        string.Join(ListSeparator, optionIds);

    public static List<int> ParseListValue(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return [];
        var ids = new List<int>();
        foreach (var part in value.Split(ListSeparator))
        {
            if (!int.TryParse(part, out var id))
                throw new RuleViolationException("Liste değeri geçersiz.");
            ids.Add(id);
        }
        return ids;
    }

    private async Task ValidateAsync(TrackItem item, Entry entry, IReadOnlyCollection<int> previouslySelected)
    {
        if (item.Frequency == Frequency.Periodic && entry.Period is null)
            throw new RuleViolationException("Periyotlu kalemde sabah, öğle veya akşam seçilmelidir.");
        if (item.Frequency != Frequency.Periodic)
            entry.Period = null;

        switch (item.MeasureType)
        {
            case MeasureType.Score:
            case MeasureType.Emoji:
                RequireWhole(entry.NumberValue, 1, 5, "Değer 1 ile 5 arasında olmalıdır.");
                OnlyNumber(entry);
                break;

            case MeasureType.YesNo:
            case MeasureType.Medicine:
                RequireWhole(entry.NumberValue, 0, 1, "Değer var (1) ya da yok (0) olmalıdır.");
                OnlyNumber(entry);
                break;

            case MeasureType.Number:
                if (entry.NumberValue is not { } n || !double.IsFinite(n))
                    throw new RuleViolationException("Bir sayı girilmelidir.");
                // Takip edilen sayılar (su, kilo, paket, nabız...) eksi olamaz; klavye de eksi işaretini almıyor (2026-11-16, kullanıcı kararı).
                if (n < 0)
                    throw new RuleViolationException("Değer 0 ya da daha büyük olmalıdır.");
                OnlyNumber(entry);
                break;

            case MeasureType.Duration:
                if (entry.NumberValue is not { } d || !double.IsFinite(d) || d < 0 || d > 24)
                    throw new RuleViolationException("Süre 0 ile 24 saat arasında olmalıdır.");
                OnlyNumber(entry);
                break;

            case MeasureType.BloodPressure:
                if (entry.NumberValue is not { } high || entry.Number2Value is not { } low
                    || !double.IsFinite(high) || !double.IsFinite(low) || high <= 0 || low <= 0)
                    throw new RuleViolationException("Tansiyon için büyük ve küçük değer girilmelidir.");
                entry.TextValue = null;
                break;

            case MeasureType.Text:
                if (string.IsNullOrWhiteSpace(entry.TextValue))
                    throw new RuleViolationException("Yazı boş olamaz.");
                entry.TextValue = entry.TextValue.Trim();
                entry.NumberValue = entry.Number2Value = null;
                break;

            case MeasureType.List:
                await ValidateListAsync(item, entry, previouslySelected);
                entry.NumberValue = entry.Number2Value = null;
                break;
        }
    }

    private async Task ValidateListAsync(TrackItem item, Entry entry, IReadOnlyCollection<int> previouslySelected)
    {
        var ids = ParseListValue(entry.TextValue);
        if (ids.Count == 0)
            throw new RuleViolationException("En az bir seçenek seçilmelidir.");
        if (ids.Distinct().Count() != ids.Count)
            throw new RuleViolationException("Aynı seçenek iki kez seçilemez.");
        if (!item.MultiSelect && ids.Count > 1)
            throw new RuleViolationException("Bu kalemde yalnızca bir seçenek seçilebilir.");

        var options = await db.Connection.Table<ListOption>()
            .Where(o => o.TrackItemId == item.Id)
            .ToListAsync();
        var allowed = options.Where(o => o.IsActive || previouslySelected.Contains(o.Id)).Select(o => o.Id).ToHashSet();
        if (!ids.All(allowed.Contains))
            throw new RuleViolationException("Seçilen seçenek bu kaleme ait değil ya da pasif.");

        entry.TextValue = FormatListValue(ids);
    }

    private static void RequireWhole(double? value, int min, int max, string message)
    {
        if (value is not { } v || v != Math.Floor(v) || v < min || v > max)
            throw new RuleViolationException(message);
    }

    private static void OnlyNumber(Entry entry)
    {
        entry.Number2Value = null;
        entry.TextValue = null;
    }
}
