using StockPriceSheetPrintService.Service.Models;

namespace StockPriceSheetPrintService.Service.Ports.Outbound
{
	public interface IJuneStore
	{
		Task<FundHolding> GetJuneSharesAmountAsync();
		Task SetJuneSharesAmountAsync(decimal amount);
		Task<FundNav?> GetLastNavAsync();
		Task SetLastNavAsync(FundNav nav);
	}
}
