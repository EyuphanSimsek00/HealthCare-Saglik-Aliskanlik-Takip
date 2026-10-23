using HealthCare.Core.Data;

namespace HealthCare.Core.Tests;

/// <summary>Testlerde saati elle ayarlamak için. Yerel saat dilimi UTC kabul edilir.</summary>
public class FixedTimeProvider(DateTime now) : TimeProvider
{
    public DateTime Now { get; set; } = now;

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public override DateTimeOffset GetUtcNow() => new(DateTime.SpecifyKind(Now, DateTimeKind.Utc));
}

/// <summary>Her test için geçici dosyada yeni bir veri tabanı açar, test bitince siler.</summary>
public abstract class DatabaseTestBase : IAsyncLifetime
{
    protected string DatabasePath { get; } = Path.Combine(Path.GetTempPath(), $"healthcare-test-{Guid.NewGuid():N}.db3");

    protected FixedTimeProvider Clock { get; } = new(new DateTime(2026, 10, 23, 10, 0, 0));

    protected HealthCareDatabase Db { get; private set; } = null!;

    public virtual async Task InitializeAsync()
    {
        Db = new HealthCareDatabase(DatabasePath, Clock);
        await Db.InitAsync();
    }

    public async Task DisposeAsync()
    {
        await Db.CloseAsync();
        try { File.Delete(DatabasePath); } catch (IOException) { }
    }
}
