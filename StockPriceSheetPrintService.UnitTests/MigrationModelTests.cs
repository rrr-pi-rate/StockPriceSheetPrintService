using Microsoft.EntityFrameworkCore;
using StockPriceSheetPrintService.Outbound.Persistence;

namespace StockPriceSheetPrintService.UnitTests
{
	public class MigrationModelTests
	{
		// MigrateAsync() kaster ved opstart, hvis modellen afviger fra seneste migrations target model
		// (PendingModelChangesWarning). Testen fanger det før deploy. Kræver ingen database-forbindelse.
		[Fact]
		public void Model_HasNoPendingChanges_ComparedToMigrations()
		{
			var options = new DbContextOptionsBuilder<StockDbContext>()
				.UseNpgsql("Host=localhost;Database=unused")
				.Options;
			using var db = new StockDbContext(options);

			Assert.False(db.Database.HasPendingModelChanges());
		}
	}
}
