using System.Net.Http.Json;
using System.Text.Json;
using DataStorage.DBCore;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace DataStorage.MesClient;

public sealed record MesPayload(string WorkOrderNo, string ProductSn, bool IsOk, string DefectCode, string StationCode, string DeviceState, DateTimeOffset Timestamp);

public sealed record MesReportResult(bool Success, string Message);

public sealed record MesClientOptions(Uri Endpoint, TimeSpan Timeout, int MaxRetryCount);

public sealed class MesHttpClient
{
    private readonly HttpClient _httpClient;
    private readonly DbHelperBase _helper;
    private readonly MesClientOptions _options;

    public MesHttpClient(HttpClient httpClient, DbHelperBase helper, MesClientOptions options)
    {
        _httpClient = httpClient;
        _helper = helper;
        _options = options;
        _httpClient.Timeout = options.Timeout;
    }

    public async Task<MesReportResult> ReportAsync(MesPayload payload, CancellationToken cancellationToken = default)
    {
        var validation = Validate(payload);
        if (!validation.Success)
        {
            return validation;
        }

        try
        {
            var response = await _httpClient.PostAsJsonAsync(_options.Endpoint, payload, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                return new MesReportResult(true, "MES上报成功。");
            }

            await CacheAsync(payload, $"HTTP {(int)response.StatusCode}", cancellationToken);
            return new MesReportResult(false, $"MES上报失败，已缓存：{(int)response.StatusCode}");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            await CacheAsync(payload, ex.Message, cancellationToken);
            return new MesReportResult(false, $"MES离线，已写入本地缓存：{ex.Message}");
        }
    }

    public async Task<int> FlushCachedAsync(CancellationToken cancellationToken = default)
    {
        return await _helper.ExecuteInTransactionAsync(async context =>
        {
            var items = (await context.MesOutboxMessages
                .Where(x => !x.Sent && x.RetryCount < _options.MaxRetryCount)
                .ToListAsync(cancellationToken))
                .OrderBy(x => x.CreatedAt)
                .ToList();

            var sent = 0;
            foreach (var item in items)
            {
                try
                {
                    var payload = JsonSerializer.Deserialize<MesPayload>(item.PayloadJson)!;
                    var response = await _httpClient.PostAsJsonAsync(_options.Endpoint, payload, cancellationToken);
                    if (response.IsSuccessStatusCode)
                    {
                        item.Sent = true;
                        item.SentAt = DateTimeOffset.Now;
                        item.LastError = "";
                        sent++;
                    }
                    else
                    {
                        item.RetryCount++;
                        item.LastError = $"HTTP {(int)response.StatusCode}";
                    }
                }
                catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
                {
                    item.RetryCount++;
                    item.LastError = ex.Message;
                }
            }

            return sent;
        }, cancellationToken: cancellationToken);
    }

    private Task CacheAsync(MesPayload payload, string reason, CancellationToken cancellationToken)
        => _helper.ExecuteInTransactionAsync(async context =>
        {
            context.MesOutboxMessages.Add(new MesOutboxMessage
            {
                MessageType = "InspectionResult",
                PayloadJson = JsonSerializer.Serialize(payload),
                RetryCount = 0,
                Sent = false,
                LastError = reason,
                CreatedAt = DateTimeOffset.Now
            });
            await Task.CompletedTask;
            return true;
        }, cancellationToken: cancellationToken);

    private static MesReportResult Validate(MesPayload payload)
    {
        if (string.IsNullOrWhiteSpace(payload.WorkOrderNo))
        {
            return new MesReportResult(false, "工单号不能为空。");
        }

        if (string.IsNullOrWhiteSpace(payload.ProductSn))
        {
            return new MesReportResult(false, "产品SN不能为空。");
        }

        if (string.IsNullOrWhiteSpace(payload.StationCode))
        {
            return new MesReportResult(false, "工位号不能为空。");
        }

        return new MesReportResult(true, "OK");
    }
}

public sealed class SimulatedMesServer : IAsyncDisposable
{
    private readonly List<MesPayload> _received = [];
    private WebApplication? _app;

    public IReadOnlyList<MesPayload> Received => _received.AsReadOnly();

    public string Url { get; private set; } = "http://127.0.0.1:5099";

    public async Task StartAsync(int port = 5099, CancellationToken cancellationToken = default)
    {
        Url = $"http://127.0.0.1:{port}";
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            Args = [],
            ApplicationName = typeof(SimulatedMesServer).Assembly.FullName
        });

        builder.WebHost.UseUrls(Url);
        _app = builder.Build();
        _app.MapPost("/api/mes/inspection", async (MesPayload payload) =>
        {
            if (string.IsNullOrWhiteSpace(payload.WorkOrderNo) || string.IsNullOrWhiteSpace(payload.ProductSn))
            {
                return Results.BadRequest(new { message = "invalid payload" });
            }

            _received.Add(payload);
            await Task.CompletedTask;
            return Results.Ok(new { message = "received", count = _received.Count });
        });

        await _app.StartAsync(cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        if (_app is not null)
        {
            await _app.StopAsync();
            await _app.DisposeAsync();
        }
    }
}
