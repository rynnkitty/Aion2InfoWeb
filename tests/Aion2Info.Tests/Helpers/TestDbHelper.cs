using Microsoft.EntityFrameworkCore;
using Aion2Info.Web.Data;

namespace Aion2Info.Tests.Helpers;

/// <summary>테스트용 인메모리 SQLite DB 헬퍼 — 테스트마다 독립된 DB를 사용한다.</summary>
public static class TestDbHelper
{
    public static AppDbContext CreateInMemoryDb()
    {
        var dbName = $"Test_{Guid.NewGuid():N}";
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={dbName};Mode=Memory;Cache=Shared")
            .Options;

        var db = new AppDbContext(options);
        db.Database.OpenConnection();
        db.Database.EnsureCreated();
        return db;
    }
}
