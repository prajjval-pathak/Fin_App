using BackEnd_API.Interfaces;
using BackEnd_API.Models;
using Microsoft.Extensions.Caching.Memory;

namespace BackEnd_API.Services
{
    public class CachedFMPService : IFMPService
    {
        private readonly IFMPService _inner;
        private readonly IMemoryCache _cache;
        private readonly ILogger<CachedFMPService> _logger;

        public CachedFMPService(IFMPService inner,
                                IMemoryCache cache,
                                ILogger<CachedFMPService> logger)
        {
            _inner = inner;
            _cache = cache;
            _logger = logger;
        }

        public async Task<Stock?> GetStockBySymbolAsync(string symbol)
        {
            return await GetOrSetAsync(
                $"fmp:stockbysymbol:{symbol}",
                TimeSpan.FromMinutes(5),
                () => _inner.GetStockBySymbolAsync(symbol));
        }

        public async Task<string> SearchCompaniesAsync(string query)
        {
            return await GetOrSetAsync(
                $"fmp:search:{query}",
                TimeSpan.FromMinutes(60),
                () => _inner.SearchCompaniesAsync(query));
        }

        public async Task<string> GetCompanyProfileAsync(string symbol)
        {
            return await GetOrSetAsync(
                $"fmp:profile:{symbol}",
                TimeSpan.FromMinutes(10),
                () => _inner.GetCompanyProfileAsync(symbol));
        }

        public async Task<string> GetKeyMetricsAsync(string symbol)
        {
            return await GetOrSetAsync(
                $"fmp:keymetrics:{symbol}",
                TimeSpan.FromMinutes(60),
                () => _inner.GetKeyMetricsAsync(symbol));
        }

        public async Task<string> GetIncomeStatementAsync(string symbol)
        {
            return await GetOrSetAsync(
                $"fmp:incomestatement:{symbol}",
                TimeSpan.FromMinutes(60),
                () => _inner.GetIncomeStatementAsync(symbol));
        }

        public async Task<string> GetBalanceSheetAsync(string symbol)
        {
            return await GetOrSetAsync(
                $"fmp:balancesheet:{symbol}",
                TimeSpan.FromMinutes(60),
                () => _inner.GetBalanceSheetAsync(symbol));
        }

        public async Task<string> GetCashFlowStatementAsync(string symbol)
        {
            return await GetOrSetAsync(
                $"fmp:cashflow:{symbol}",
                TimeSpan.FromMinutes(60),
                () => _inner.GetCashFlowStatementAsync(symbol));
        }

        private async Task<T> GetOrSetAsync<T>(
            string rawKey,
            TimeSpan ttl,
            Func<Task<T>> factory)
        {
            var key = rawKey.ToLowerInvariant();

            if (_cache.TryGetValue(key, out T? cached))
            {
                _logger.LogInformation(
                    "[FMP CACHE] HIT   key={Key}", key);
                return cached!;
            }

            var sw = System.Diagnostics.Stopwatch.StartNew();
            var value = await factory();
            sw.Stop();

            _cache.Set(key, value, ttl);
            _logger.LogInformation(
                "[FMP CACHE] MISS  key={Key} ttl={Ttl}min took={ElapsedMs}ms",
                key, ttl.TotalMinutes, sw.ElapsedMilliseconds);
            return value;
        }
    }
}
