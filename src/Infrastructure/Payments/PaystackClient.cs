using Microsoft.Extensions.Configuration;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Banking.Infrastructure.Payments;

public class PaystackClient
{
    private readonly HttpClient _http;
    private readonly string _secret;
    private readonly string _baseUrl;

    public PaystackClient(HttpClient http, IConfiguration config)
    {
        _http = http;
        _secret = config["Paystack:SecretKey"] ?? "";
        _baseUrl = config["Paystack:BaseUrl"] ?? "https://api.paystack.co";
        if (!string.IsNullOrWhiteSpace(_secret))
        {
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _secret);
        }
    }

    public async Task<JsonDocument> InitializeTransactionAsync(string email, int amountKobo, string reference)
    {
        var payload = new { email, amount = amountKobo, reference };
        var res = await _http.PostAsync($"{_baseUrl}/transaction/initialize",
            new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json"));
        res.EnsureSuccessStatusCode();
        var stream = await res.Content.ReadAsStreamAsync();
        return await JsonDocument.ParseAsync(stream);
    }
}
