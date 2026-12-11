using StockPriceSheetPrintService.Service.Models;
using StockPriceSheetPrintService.Service.Ports.Outbound;

namespace StockPriceSheetPrintService.UnitTests.TestDoubles
{
	public class FakeJuneStore : IJuneStore
	{
		public FundHolding Holding { get; set; } = new(0m, DateTime.UtcNow);

		public Task<FundHolding> GetJuneSharesAmountAsync() => Task.FromResult(Holding);
		public Task SetJuneSharesAmountAsync(decimal amount) => Task.CompletedTask;

		public FundNav? LastNav { get; set; }
		public Task<FundNav?> GetLastNavAsync() => Task.FromResult(LastNav);
		public bool ThrowOnSetLastNav { get; set; }
		public Task SetLastNavAsync(FundNav nav)
		{
			if (ThrowOnSetLastNav)
				throw new StockPriceSheetPrintService.Service.Exceptions.JuneStoreException("db down", new InvalidOperationException());
			LastNav = nav;
			return Task.CompletedTask;
		}
	}
}
