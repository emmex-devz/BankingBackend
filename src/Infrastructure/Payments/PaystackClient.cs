
using Microsoft.Extensions.Configuration;
using System;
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

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_secret);

    public PaystackClient(HttpClient http, IConfiguration config)
    {
        _http = http;
        _secret = config["Paystack:SecretKey"] ?? "";
        _baseUrl = config["Paystack:BaseUrl"] ?? "https://api.paystack.co";

        if (IsConfigured)
        {
            _http.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", _secret);
        }
    }

    public async Task<JsonDocument> InitializeTransactionAsync(
        string email,
        int amountKobo,
        string reference)
    {
        if (!IsConfigured)
        {
            throw new InvalidOperationException(
                "Paystack is not configured. Add a Paystack test secret key.");
        }

        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email is required.");

        if (amountKobo <= 0)
            throw new ArgumentException("Amount must be greater than zero.");

        if (string.IsNullOrWhiteSpace(reference) ||
            reference.Length < 8 ||
            reference.Length > 100)
        {
            throw new ArgumentException("Invalid payment reference.");
        }

        var payload = new
        {
            email,
            amount = amountKobo,
            reference
        };

        var response = await _http.PostAsync(
            $"{_baseUrl}/transaction/initialize",
            new StringContent(
                JsonSerializer.Serialize(payload),
                Encoding.UTF8,
                "application/json"));

        response.EnsureSuccessStatusCode();

        var stream = await response.Content.ReadAsStreamAsync();

        return await JsonDocument.ParseAsync(stream);
    }
}
