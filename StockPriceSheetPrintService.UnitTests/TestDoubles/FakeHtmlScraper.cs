using StockPriceSheetPrintService.Service;
using StockPriceSheetPrintService.Service.Models;
using StockPriceSheetPrintService.Service.Ports.Outbound;

namespace StockPriceSheetPrintService.UnitTests.TestDoubles
{
	public class FakeHtmlScraper : IHtmlScraper
	{
		public FundNav? JuneNav { get; set; }
		public Exception? JuneException { get; set; }

		public Task<FundNav?> GetJuneNavAsync(string url, ClientContext ctx, CancellationToken token)
		{
			if (JuneException != null)
				throw JuneException;
			return Task.FromResult(JuneNav);
		}
	}
}
