using Microsoft.EntityFrameworkCore;
using StockPriceSheetPrintService.Outbound.Persistence;
using StockPriceSheetPrintService.Service.Exceptions;
using StockPriceSheetPrintService.Service.Models;
using StockPriceSheetPrintService.UnitTests.TestDoubles;

namespace StockPriceSheetPrintService.UnitTests
{
	public class DbJuneStoreTests
	{
		private sealed class ThrowingDbContextFactory : IDbContextFactory<StockDbContext>
		{
			public StockDbContext CreateDbContext() => throw new InvalidOperationException("db down");

			public Task<StockDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default) =>
				throw new InvalidOperationException("db down");
		}

		private static DbJuneStore CreateStore(IDbContextFactory<StockDbContext>? factory = null) =>
			new(factory ?? new InMemoryDbContextFactory(), new TestLogger<DbJuneStore>());

		[Fact]
		public async Task GetLastNavAsync_ReturnsNull_WhenNothingSaved()
		{
			var store = CreateStore();

			Assert.Null(await store.GetLastNavAsync());
		}

		[Fact]
		public async Task GetLastNavAsync_ReturnsNull_WhenOnlySharesAmountSaved()
		{
			var store = CreateStore();
			await store.SetJuneSharesAmountAsync(10m);

			Assert.Null(await store.GetLastNavAsync());
		}

		[Fact]
		public async Task SetLastNavAsync_ThenGetLastNavAsync_ReturnsSavedNav()
		{
			var store = CreateStore();

			await store.SetLastNavAsync(new FundNav { Nav = 123.45m, Date = new DateTime(2026, 12, 10, 13, 0, 0) });

			var nav = await store.GetLastNavAsync();
			Assert.NotNull(nav);
			Assert.Equal(123.45m, nav!.Nav);
			Assert.Equal(new DateTime(2026, 12, 10), nav.Date);
		}

		[Fact]
		public async Task SetLastNavAsync_UpdatesExistingRow_AndKeepsSharesAmount()
		{
			var store = CreateStore();
			await store.SetJuneSharesAmountAsync(10m);

			await store.SetLastNavAsync(new FundNav { Nav = 100m, Date = new DateTime(2026, 12, 9) });
			await store.SetLastNavAsync(new FundNav { Nav = 110m, Date = new DateTime(2026, 12, 10) });

			var nav = await store.GetLastNavAsync();
			Assert.Equal(110m, nav!.Nav);
			Assert.Equal(10m, (await store.GetJuneSharesAmountAsync()).Amount);
		}

		[Fact]
		public async Task SetJuneSharesAmountAsync_KeepsLastNav()
		{
			var store = CreateStore();
			await store.SetLastNavAsync(new FundNav { Nav = 100m, Date = new DateTime(2026, 12, 9) });

			await store.SetJuneSharesAmountAsync(25m);

			Assert.Equal(100m, (await store.GetLastNavAsync())!.Nav);
			Assert.Equal(25m, (await store.GetJuneSharesAmountAsync()).Amount);
		}

		[Fact]
		public async Task GetJuneSharesAmountAsync_ReturnsZero_WhenNothingSaved()
		{
			var store = CreateStore();

			Assert.Equal(0m, (await store.GetJuneSharesAmountAsync()).Amount);
		}

		[Fact]
		public async Task GetLastNavAsync_ThrowsJuneStoreException_WhenDbFails()
		{
			var store = CreateStore(new ThrowingDbContextFactory());

			await Assert.ThrowsAsync<JuneStoreException>(() => store.GetLastNavAsync());
		}

		[Fact]
		public async Task SetLastNavAsync_ThrowsJuneStoreException_WhenDbFails()
		{
			var store = CreateStore(new ThrowingDbContextFactory());

			await Assert.ThrowsAsync<JuneStoreException>(() => store.SetLastNavAsync(new FundNav { Nav = 1m, Date = DateTime.UtcNow }));
		}
	}
}
