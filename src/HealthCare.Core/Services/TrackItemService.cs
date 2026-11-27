using HealthCare.Core.Data;
using HealthCare.Core.Models;

namespace HealthCare.Core.Services;

/// <summary>Kalem ve liste seçeneği işlemleri. Kalemler ve seçenekler silinmez, pasife çekilir.</summary>
public class TrackItemService(HealthCareDatabase db, TimeProvider? time = null)
{
    /// <summary>Her alanda (günlük, sağlık) en fazla bu kadar aktif kalem olabilir.</summary>
    public const int MaxActiveItemsPerArea = 7;

    public const string BloodPressureUnit = "mmHg";

    private readonly TimeProvider _time = time ?? TimeProvider.System;

    /// <summary>Alana eklenebilecek ölçüm tipleri. Tansiyon ve ilaç yalnızca sağlık alanındadır.</summary>
    public static IReadOnlyList<MeasureType> AllowedTypes(Area area) =>
        Enum.GetValues<MeasureType>()
            .Where(t => area == Area.Health || t is not (MeasureType.BloodPressure or MeasureType.Medicine))
            .ToList();

    public Task<List<TrackItem>> GetActiveItemsAsync(Area area) =>
        db.Connection.Table<TrackItem>()
            .Where(i => i.Area == area && i.IsActive)
            .OrderBy(i => i.SortOrder)
            .ToListAsync();

    /// <summary>Alanın bütün kalemleri: önce aktifler, sonra pasifler; kendi içinde sıralı (kalem geçmişi, ayarlar).</summary>
    public async Task<List<TrackItem>> GetAllItemsAsync(Area area) =>
        (await db.Connection.Table<TrackItem>().Where(i => i.Area == area).ToListAsync())
            .OrderByDescending(i => i.IsActive)
            .ThenBy(i => i.SortOrder)
            .ToList();

    public Task<TrackItem> GetItemAsync(int id) => db.Connection.GetAsync<TrackItem>(id);

    /// <summary>
    /// Aynı adla pasife çekilmiş kalemi bulur (Kalem ekle'deki hazır kalem çipi için). Aynı adla aktif kalem varsa
    /// null döner: o durumda çip zaten "eklendi" sayılır, yeniden aktif etme de engellenirdi. Birden fazla pasif
    /// kalem varsa en son oluşturulan seçilir.
    /// </summary>
    public async Task<TrackItem?> FindInactiveByNameAsync(Area area, string name) =>
        FindInactiveByName(await GetAllItemsAsync(area), name);

    /// <summary>
    /// <see cref="FindInactiveByNameAsync"/>'in listeyle çalışan hâli. Kalem ekle çipleri her açılışta tek sorguyla
    /// aldığı listeyi tekrar tekrar veri tabanına gitmeden taramak için bunu kullanır.
    /// </summary>
    public static TrackItem? FindInactiveByName(IReadOnlyCollection<TrackItem> itemsOfArea, string name)
    {
        var wanted = name.Trim();
        bool SameName(TrackItem i) => string.Equals(i.Name, wanted, StringComparison.CurrentCultureIgnoreCase);

        if (itemsOfArea.Any(i => i.IsActive && SameName(i)))
            return null;
        return itemsOfArea.Where(i => !i.IsActive && SameName(i)).OrderByDescending(i => i.Id).FirstOrDefault();
    }

    /// <summary>
    /// Yeni kalem ekler. Liste kalemlerinde <paramref name="listOptions"/> başlangıç seçenekleridir;
    /// en az bir seçenek gerekir ve seçenekler kalem kaydedilmeden önce denetlenir.
    /// </summary>
    public async Task<TrackItem> AddItemAsync(TrackItem item, IEnumerable<string>? listOptions = null)
    {
        item.Name = item.Name.Trim();
        if (item.Name.Length == 0)
            throw new RuleViolationException("Kalemin adı boş olamaz.");
        if (!AllowedTypes(item.Area).Contains(item.MeasureType))
            throw new RuleViolationException("Tansiyon ve ilaç yalnızca Sağlık alanına eklenebilir.");

        var active = await GetActiveItemsAsync(item.Area);
        if (active.Count >= MaxActiveItemsPerArea)
            throw new RuleViolationException($"Bu alanda en fazla {MaxActiveItemsPerArea} kalem olabilir.");
        if (active.Any(i => string.Equals(i.Name, item.Name, StringComparison.CurrentCultureIgnoreCase)))
            throw new RuleViolationException("Bu alanda aynı adla bir kalem zaten var.");

        var options = item.MeasureType == MeasureType.List ? CheckInitialOptions(listOptions) : [];

        if (item.MeasureType == MeasureType.BloodPressure)
            item.Unit = BloodPressureUnit;
        if (item.MeasureType == MeasureType.Duration)
            item.Unit = null;
        if (item.MeasureType != MeasureType.List)
            item.MultiSelect = false;
        if (item.MeasureType != MeasureType.Medicine)
            item.Dose = null;
        item.Icon = string.IsNullOrWhiteSpace(item.Icon) ? null : item.Icon.Trim();

        item.Id = 0;
        item.IsActive = true;
        item.IsBuiltIn = false;
        item.SortOrder = active.Count == 0 ? 0 : active.Max(i => i.SortOrder) + 1;
        item.CreatedAt = _time.GetLocalNow().DateTime;
        await db.Connection.InsertAsync(item);

        foreach (var text in options)
            await AddOptionAsync(item.Id, text);

        return item;
    }

    private static List<string> CheckInitialOptions(IEnumerable<string>? listOptions)
    {
        var options = (listOptions ?? []).Select(CheckOptionText).ToList();
        if (options.Count == 0)
            throw new RuleViolationException("Liste kalemine en az bir seçenek eklenmelidir.");
        if (options.Distinct(StringComparer.CurrentCultureIgnoreCase).Count() != options.Count)
            throw new RuleViolationException("Aynı seçenek iki kez eklenemez.");
        return options;
    }

    public async Task DeactivateItemAsync(int itemId)
    {
        var item = await GetItemAsync(itemId);
        if (item.IsBuiltIn && item.Name == BuiltInNames.Note)
            throw new RuleViolationException("Not kalemi pasife çekilemez; not alanı bu kaleme bağlıdır.");
        item.IsActive = false;
        await db.Connection.UpdateAsync(item);
    }

    /// <summary>
    /// Pasif kalemi yeniden aktif eder; eski kayıtları kaldığı yerden devam eder. Alanda 7 aktif kalem varsa ya da
    /// aynı adla aktif bir kalem varsa engellenir. Kalem ana ekranda sona eklenir.
    /// </summary>
    public async Task ReactivateItemAsync(int itemId)
    {
        var item = await GetItemAsync(itemId);
        if (item.IsActive)
            return;

        var active = await GetActiveItemsAsync(item.Area);
        if (active.Count >= MaxActiveItemsPerArea)
            throw new RuleViolationException($"Bu alanda {MaxActiveItemsPerArea}/{MaxActiveItemsPerArea} kalem var. Yeniden aktif etmek için önce bir kalemi pasife çekmek gerekir.");
        if (active.Any(i => string.Equals(i.Name, item.Name, StringComparison.CurrentCultureIgnoreCase)))
            throw new RuleViolationException("Bu alanda aynı adla aktif bir kalem zaten var.");

        item.IsActive = true;
        item.SortOrder = active.Count == 0 ? 0 : active.Max(i => i.SortOrder) + 1;
        await db.Connection.UpdateAsync(item);
    }

    /// <summary>
    /// Alanın aktif kalemlerini Ayarlar'da sürükle-bırakla oluşan sıraya göre yeniden numaralar (0..n-1).
    /// Liste alanın aktif kalemlerinin tamamını, her birini bir kez içermeli.
    /// </summary>
    public async Task ReorderItemsAsync(Area area, IReadOnlyList<int> orderedIds)
    {
        var active = await GetActiveItemsAsync(area);
        var byId = active.ToDictionary(i => i.Id);
        // Ekran eski bir listeyi gösteriyor olabilir (ör. arada kalem pasife çekildi); yarım bir sırayı yazmak
        // kalemleri yanlış yere atar, o yüzden liste birebir tutmuyorsa hiçbir şey yazılmaz.
        if (orderedIds.Count != byId.Count || !orderedIds.ToHashSet().SetEquals(byId.Keys))
            throw new RuleViolationException("Kalem listesi değişmiş; sıra kaydedilemedi.");

        for (var i = 0; i < orderedIds.Count; i++)
            byId[orderedIds[i]].SortOrder = i;
        await db.Connection.UpdateAllAsync(active);
    }

    /// <summary>
    /// Kalemi düzenler: ad, birim (yalnızca sayı) ve doz (yalnızca ilaç). Ölçüm tipi, alan ve sıklık değişmez
    /// (eski kayıtlar anlamını yitirmesin). Not kaleminin adı değişmez; aktif kalemde aynı alanda aynı ad olamaz.
    /// Simge seçicide görünen neyse o yazılır: boş verilirse kalem simgesiz kalır ve ekranda adının baş harfi görünür.
    /// </summary>
    public async Task UpdateItemAsync(int itemId, string name, string? unit, string? dose, string? icon)
    {
        var item = await GetItemAsync(itemId);
        name = name.Trim();
        if (name.Length == 0)
            throw new RuleViolationException("Kalemin adı boş olamaz.");
        if (item.IsBuiltIn && item.Name == BuiltInNames.Note && name != item.Name)
            throw new RuleViolationException("Not kaleminin adı değiştirilemez.");
        if (item.IsActive)
        {
            var active = await GetActiveItemsAsync(item.Area);
            if (active.Any(i => i.Id != item.Id && string.Equals(i.Name, name, StringComparison.CurrentCultureIgnoreCase)))
                throw new RuleViolationException("Bu alanda aynı adla bir kalem zaten var.");
        }

        item.Name = name;
        if (item.MeasureType == MeasureType.Number)
            item.Unit = string.IsNullOrWhiteSpace(unit) ? null : unit.Trim();
        if (item.MeasureType == MeasureType.Medicine)
            item.Dose = string.IsNullOrWhiteSpace(dose) ? null : dose.Trim();
        item.Icon = string.IsNullOrWhiteSpace(icon) ? null : icon.Trim();
        await db.Connection.UpdateAsync(item);
    }

    /// <summary>Liste kaleminin seçenekleri; pasifler yalnızca istenirse (eski kayıtları göstermek için).</summary>
    public async Task<List<ListOption>> GetOptionsAsync(int itemId, bool includeInactive = false)
    {
        var options = await db.Connection.Table<ListOption>()
            .Where(o => o.TrackItemId == itemId)
            .OrderBy(o => o.SortOrder)
            .ToListAsync();
        return includeInactive ? options : options.Where(o => o.IsActive).ToList();
    }

    public async Task<ListOption> AddOptionAsync(int itemId, string text)
    {
        var item = await GetItemAsync(itemId);
        if (item.MeasureType != MeasureType.List)
            throw new RuleViolationException("Seçenek yalnızca liste kalemine eklenebilir.");

        text = CheckOptionText(text);
        var all = await GetOptionsAsync(itemId, includeInactive: true);
        if (all.Any(o => o.IsActive && string.Equals(o.Text, text, StringComparison.CurrentCultureIgnoreCase)))
            throw new RuleViolationException("Bu seçenek listede zaten var.");

        var option = new ListOption
        {
            TrackItemId = itemId,
            Text = text,
            SortOrder = all.Count == 0 ? 0 : all.Max(o => o.SortOrder) + 1,
        };
        await db.Connection.InsertAsync(option);
        return option;
    }

    /// <summary>Seçeneğin adını değiştirir. Kayıtlar Id tuttuğu için eski kayıtlar yeni adla görünür.</summary>
    public async Task RenameOptionAsync(int optionId, string newText)
    {
        var option = await db.Connection.GetAsync<ListOption>(optionId);
        newText = CheckOptionText(newText);

        var siblings = await GetOptionsAsync(option.TrackItemId);
        if (siblings.Any(o => o.Id != optionId && string.Equals(o.Text, newText, StringComparison.CurrentCultureIgnoreCase)))
            throw new RuleViolationException("Bu seçenek listede zaten var.");

        option.Text = newText;
        await db.Connection.UpdateAsync(option);
    }

    /// <summary>Seçeneği pasife çeker; eski kayıtlarda görünmeye devam eder. Son aktif seçenek pasife çekilemez.</summary>
    public async Task DeactivateOptionAsync(int optionId)
    {
        var option = await db.Connection.GetAsync<ListOption>(optionId);
        if ((await GetOptionsAsync(option.TrackItemId)).Count(o => o.Id != optionId) == 0)
            throw new RuleViolationException("Liste kaleminde en az bir seçenek kalmalıdır.");
        option.IsActive = false;
        await db.Connection.UpdateAsync(option);
    }

    private static string CheckOptionText(string text)
    {
        text = text.Trim();
        if (text.Length == 0)
            throw new RuleViolationException("Seçenek boş olamaz.");
        return text;
    }
}
