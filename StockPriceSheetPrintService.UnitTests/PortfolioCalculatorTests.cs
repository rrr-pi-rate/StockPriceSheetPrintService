using Microsoft.Extensions.Configuration;
using StockPriceSheetPrintService.Service;
using StockPriceSheetPrintService.Service.Application;
using StockPriceSheetPrintService.Service.Models;
using StockPriceSheetPrintService.UnitTests.TestDoubles;
using System.Net;

namespace StockPriceSheetPrintService.UnitTests
{
	public class PortfolioCalculatorTests
	{
		private static readonly ClientContext Ctx = new(Guid.NewGuid(), "Test", DateTimeOffset.UtcNow);

		// Ingen currency-elementer nødvendige – "DKK" er altid 1:1 i cachen,
		// og alle testens kurser bruger DKK, så valutakonvertering bliver en no-op.
		private const string EmptyNationalbankXml = "<currencies></currencies>";

		private sealed record Fixture(
			PortfolioCalculator Calculator,
			FakeHtmlScraper HtmlScraper,
			FakeMarketStackService MarketStackService,
			FakeNordnetSymbolStore SymbolStore,
			FakeYahooFinanceClinet YahooFinanceClient,
			FakeJuneStore JuneStore,
			TestLogger<PortfolioCalculator> Logger);

		private static Fixture CreateCalculator(string symbol, int multiplier)
		{
			var juneStore = new FakeJuneStore();
			var logger = new TestLogger<PortfolioCalculator>();
			var configuration = new ConfigurationBuilder().Build();
			var htmlScraper = new FakeHtmlScraper();
			var marketStackService = new FakeMarketStackService();
			var yahooFinanceClient = new FakeYahooFinanceClinet();
			var symbolStore = new FakeNordnetSymbolStore
			{
				Symbols = new Dictionary<string, decimal> { [symbol] = multiplier }
			};

			var calculator = new PortfolioCalculator(
				new FakeHttpClientFactory(HttpStatusCode.OK, EmptyNationalbankXml),
				logger,
				htmlScraper,
				marketStackService,
				configuration,
				juneStore,
				yahooFinanceClient,
				symbolStore);

			return new Fixture(calculator, htmlScraper, marketStackService, symbolStore, yahooFinanceClient, juneStore, logger);
		}

		[Fact]
		public async Task FindTotalJuneValueAsync_SavesNav_WhenScrapeSucceeds()
		{
			var fixture = CreateCalculator("TEST", multiplier: 1);
			fixture.JuneStore.Holding = new FundHolding(10m, DateTime.UtcNow);
			fixture.HtmlScraper.JuneNav = new FundNav { Nav = 150m, Date = new DateTime(2026, 12, 10) };

			var value = await fixture.Calculator.FindTotalJuneValueAsync(Ctx, CancellationToken.None);

			Assert.Equal(1500m, value);
			Assert.Equal(150m, fixture.JuneStore.LastNav!.Nav);
		}

		[Fact]
		public async Task FindTotalJuneValueAsync_StillReturnsValue_WhenSavingNavFails()
		{
			var fixture = CreateCalculator("TEST", multiplier: 1);
			fixture.JuneStore.Holding = new FundHolding(10m, DateTime.UtcNow);
			fixture.JuneStore.ThrowOnSetLastNav = true;
			fixture.HtmlScraper.JuneNav = new FundNav { Nav = 150m, Date = new DateTime(2026, 12, 10) };

			var value = await fixture.Calculator.FindTotalJuneValueAsync(Ctx, CancellationToken.None);

			Assert.Equal(1500m, value);
			Assert.Contains(fixture.Logger.Messages, m => m.Contains("Kunne ikke gemme seneste NAV"));
		}

		[Fact]
		public async Task FindTotalJuneValueAsync_Rethrows_WhenCancelled()
		{
			var fixture = CreateCalculator("TEST", multiplier: 1);
			fixture.HtmlScraper.JuneException = new OperationCanceledException();
			using var cts = new CancellationTokenSource();
			await cts.CancelAsync();

			await Assert.ThrowsAsync<OperationCanceledException>(() => fixture.Calculator.FindTotalJuneValueAsync(Ctx, cts.Token));
		}

		[Fact]
		public async Task FindTotalJuneValueAsync_UsesLastNav_AndWarns_WhenScrapeThrows()
		{
			var fixture = CreateCalculator("TEST", multiplier: 1);
			fixture.JuneStore.Holding = new FundHolding(10m, DateTime.UtcNow);
			fixture.JuneStore.LastNav = new FundNav { Nav = 140m, Date = new DateTime(2026, 12, 10) };
			fixture.HtmlScraper.JuneException = new HttpRequestException("SSL handshake failed");

			var value = await fixture.Calculator.FindTotalJuneValueAsync(Ctx, CancellationToken.None);

			Assert.Equal(1400m, value);
			Assert.Contains(fixture.Logger.Messages, m => m.Contains("sidste kendte NAV"));
		}

		[Fact]
		public async Task FindTotalJuneValueAsync_UsesLastNav_WhenScrapeReturnsNull()
		{
			var fixture = CreateCalculator("TEST", multiplier: 1);
			fixture.JuneStore.Holding = new FundHolding(10m, DateTime.UtcNow);
			fixture.JuneStore.LastNav = new FundNav { Nav = 140m, Date = new DateTime(2026, 12, 10) };

			var value = await fixture.Calculator.FindTotalJuneValueAsync(Ctx, CancellationToken.None);

			Assert.Equal(1400m, value);
		}

		[Fact]
		public async Task FindTotalJuneValueAsync_ReturnsZero_WhenScrapeFailsAndNoStoredNav()
		{
			var fixture = CreateCalculator("TEST", multiplier: 1);
			fixture.HtmlScraper.JuneException = new HttpRequestException("SSL handshake failed");

			var value = await fixture.Calculator.FindTotalJuneValueAsync(Ctx, CancellationToken.None);

			Assert.Equal(0m, value);
		}

		[Fact]
		public async Task CalculateTotalStockValueAsync_UsesYahooPrice_AndNeverCallsMarketStack_WhenYahooSucceeds()
		{
			var fixture = CreateCalculator("TEST", multiplier: 10);
			fixture.YahooFinanceClient.YahooResultsBySymbol["TEST"] = new FundNav { Nav = 100m, Currency = "DKK", Date = DateTime.UtcNow };

			var total = await fixture.Calculator.CalculateTotalStockValueAsync(Ctx, CancellationToken.None);

			Assert.Equal(1000m, total);
			Assert.Equal(0, fixture.MarketStackService.CallCountBySymbol.GetValueOrDefault("TEST"));
		}

		[Fact]
		public async Task CalculateTotalStockValueAsync_FallsBackToMarketStack_WhenYahooReturnsNoData()
		{
			var fixture = CreateCalculator("TEST", multiplier: 10);
			// Ingen Yahoo-resultat konfigureret -> GetFromYahooApiAsync returnerer null
			fixture.MarketStackService.PricesBySymbol["TEST"] = new StockPrice { Symbol = "TEST", Close = 50m, Currency = "DKK" };

			var total = await fixture.Calculator.CalculateTotalStockValueAsync(Ctx, CancellationToken.None);

			Assert.Equal(500m, total);
			Assert.Equal(1, fixture.MarketStackService.CallCountBySymbol["TEST"]);
		}

		[Fact]
		public async Task CalculateTotalStockValueAsync_FallsBackToMarketStack_WhenYahooReturnsZeroNav()
		{
			var fixture = CreateCalculator("TEST", multiplier: 10);
			fixture.YahooFinanceClient.YahooResultsBySymbol["TEST"] = new FundNav { Nav = 0m, Currency = "DKK", Date = DateTime.UtcNow };
			fixture.MarketStackService.PricesBySymbol["TEST"] = new StockPrice { Symbol = "TEST", Close = 50m, Currency = "DKK" };

			var total = await fixture.Calculator.CalculateTotalStockValueAsync(Ctx, CancellationToken.None);

			Assert.Equal(500m, total);
		}

		[Fact]
		public async Task CalculateTotalStockValueAsync_FallsBackToMarketStack_WhenYahooThrows()
		{
			var fixture = CreateCalculator("TEST", multiplier: 10);
			fixture.YahooFinanceClient.SymbolsThatThrow.Add("TEST");
			fixture.MarketStackService.PricesBySymbol["TEST"] = new StockPrice { Symbol = "TEST", Close = 75m, Currency = "DKK" };

			var total = await fixture.Calculator.CalculateTotalStockValueAsync(Ctx, CancellationToken.None);

			Assert.Equal(750m, total);
			Assert.Equal(1, fixture.MarketStackService.CallCountBySymbol["TEST"]);
		}

		[Fact]
		public async Task CalculateTotalStockValueAsync_ContributesZero_WhenBothYahooAndMarketStackFail()
		{
			var fixture = CreateCalculator("TEST", multiplier: 10);
			// Hverken Yahoo- eller MarketStack-resultat konfigureret -> begge returnerer null

			var total = await fixture.Calculator.CalculateTotalStockValueAsync(Ctx, CancellationToken.None);

			Assert.Equal(0m, total);
			Assert.Equal(1, fixture.MarketStackService.CallCountBySymbol["TEST"]);
		}
	}
}
