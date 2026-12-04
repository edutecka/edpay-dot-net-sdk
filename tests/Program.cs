using System;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using EDPay.Sdk;
using EDPay.Sdk.Resources;

internal static class Program
{
    private static async Task<int> Main()
    {
        try
        {
            await PrivateWalletAccountCheckoutUsesPartnerAuthenticationAndSelectedMode();
            await HostedCheckoutChallengeOmitsPartnerKeysAndSendsIdempotencyKey();
            await InvoiceWalletChallengeUsesPublicRouteAndOmitsPartnerKeys();
            await HostedDeviceApprovalUsesAccountNumberWithoutPartnerKeys();
            await HostedEmailCodeCanBeResentWithoutPartnerKeys();
            await InvoiceEmailCodeCanBeResentWithoutPartnerKeys();
            await CodeConfirmationOmitsPartnerKeysAndIncludesGeneration();
            await ChallengeStatusUsesPartnerReadRoute();
            await PartnerCancellationUsesDeleteBodyAndKeepsParentPaymentRoute();
            await InvoiceCancellationUsesPublicRouteAndOmitsPartnerKeys();
            await PublicChallengeSupportsQrModeWithoutAccountNumber();
            await PartnerAccountCheckoutSupportsDeviceApproval();
            await PartnerQrCheckoutUsesTotpMode();
            InvalidCodesAndGenerationsFailBeforeRequest();
            Console.WriteLine("EDPay Wallet SDK contract checks passed (14 checks).");
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return 1;
        }
    }

    private static async Task PrivateWalletAccountCheckoutUsesPartnerAuthenticationAndSelectedMode()
    {
        var handler = new CapturingHandler();
        var client = CreateClient(handler);

        await client.Payments.PrivateCheckoutEdpayWalletAccountAsync(
            "pay_123", "12345678", EdpayWalletPaymentAuthorizationMode.EmailCode, "ORDER-WALLET-CODE-0001");

        Equal(HttpMethod.Post, handler.Method, "private wallet method");
        Equal("/v1/payments/pay_123/private-checkout", handler.Path, "private wallet route");
        Equal("ORDER-WALLET-CODE-0001", handler.IdempotencyKey, "private idempotency key");
        Equal("pk_test_" + new string('a', 24), handler.PublicKey, "private public-key header");
        Equal("sk_test_" + new string('b', 64), handler.PrivateKey, "private private-key header");
        using var body = JsonDocument.Parse(handler.Body!);
        Equal("edpay_wallet", body.RootElement.GetProperty("method").GetString(), "wallet method field");
        Equal("12345678", body.RootElement.GetProperty("account_number").GetString(), "wallet account field");
        Equal("email_code", body.RootElement.GetProperty("authorization_mode").GetString(), "wallet authorization field");
    }

    private static async Task HostedCheckoutChallengeOmitsPartnerKeysAndSendsIdempotencyKey()
    {
        var handler = new CapturingHandler();
        var client = CreateClient(handler);

        await client.Public.CreateCheckoutWalletChallengeAsync(
            "token/with-special", EdpayWalletAuthorizationMode.EmailCode, "ORDER-HOSTED-WALLET-0001", "12345678");

        Equal(HttpMethod.Post, handler.Method, "hosted challenge method");
        Equal("/v1/payments/checkouts/token%2Fwith-special/edpay-wallet/challenge", handler.Path, "hosted challenge route");
        Equal("ORDER-HOSTED-WALLET-0001", handler.IdempotencyKey, "hosted idempotency key");
        Equal(null, handler.PublicKey, "hosted challenge public-key omission");
        Equal(null, handler.PrivateKey, "hosted challenge private-key omission");
        using var body = JsonDocument.Parse(handler.Body!);
        Equal("email_code", body.RootElement.GetProperty("authorization_mode").GetString(), "hosted challenge mode");
        Equal("12345678", body.RootElement.GetProperty("account_number").GetString(), "hosted challenge account");
    }

    private static async Task CodeConfirmationOmitsPartnerKeysAndIncludesGeneration()
    {
        var handler = new CapturingHandler();
        var client = CreateClient(handler);

        await client.Public.ConfirmWalletChallengeCodeAsync(
            "wpc_abcd1234", 2, "87654321", "ORDER-CODE-CONFIRM-0001");

        Equal("/v1/payments/edpay-wallet/confirm-code", handler.Path, "confirmation route");
        Equal(null, handler.PublicKey, "confirmation public-key omission");
        Equal(null, handler.PrivateKey, "confirmation private-key omission");
        Equal("ORDER-CODE-CONFIRM-0001", handler.IdempotencyKey, "confirmation idempotency key");
        using var body = JsonDocument.Parse(handler.Body!);
        Equal("wpc_abcd1234", body.RootElement.GetProperty("challenge_id").GetString(), "confirmation challenge ID");
        Equal(2, body.RootElement.GetProperty("generation").GetInt32(), "confirmation generation");
        Equal("87654321", body.RootElement.GetProperty("confirmation_code").GetString(), "confirmation code");
    }

    private static async Task InvoiceWalletChallengeUsesPublicRouteAndOmitsPartnerKeys()
    {
        var handler = new CapturingHandler();
        var client = CreateClient(handler);

        await client.Public.CreateInvoiceWalletChallengeAsync(
            "link_123", EdpayWalletAuthorizationMode.EmailCode, "ORDER-INVOICE-CHALLENGE-0001", "12345678");

        Equal("/v1/invoices/checkouts/link_123/edpay-wallet/challenge", handler.Path, "invoice challenge route");
        Equal(null, handler.PublicKey, "invoice challenge public-key omission");
        Equal(null, handler.PrivateKey, "invoice challenge private-key omission");
        using var body = JsonDocument.Parse(handler.Body!);
        Equal("email_code", body.RootElement.GetProperty("authorization_mode").GetString(), "invoice challenge mode");
        Equal("12345678", body.RootElement.GetProperty("account_number").GetString(), "invoice challenge account");
    }

    private static async Task HostedDeviceApprovalUsesAccountNumberWithoutPartnerKeys()
    {
        var handler = new CapturingHandler();
        var client = CreateClient(handler);

        await client.Public.CreateCheckoutWalletChallengeAsync(
            "checkout_token", EdpayWalletAuthorizationMode.DeviceApproval, "ORDER-DEVICE-APPROVAL-0001", "12345678");

        Equal(null, handler.PublicKey, "device approval public-key omission");
        using var body = JsonDocument.Parse(handler.Body!);
        Equal("device_approval", body.RootElement.GetProperty("authorization_mode").GetString(), "device approval mode");
        Equal("12345678", body.RootElement.GetProperty("account_number").GetString(), "device approval account");
    }

    private static async Task HostedEmailCodeCanBeResentWithoutPartnerKeys()
    {
        var handler = new CapturingHandler();
        var client = CreateClient(handler);

        await client.Public.ResendCheckoutWalletEmailCodeAsync("checkout_token", "wpc_abcd1234", 2);

        Equal(HttpMethod.Post, handler.Method, "checkout resend method");
        Equal("/v1/payments/checkouts/checkout_token/edpay-wallet/challenge/resend", handler.Path, "checkout resend route");
        Equal(null, handler.PublicKey, "checkout resend public-key omission");
        using var body = JsonDocument.Parse(handler.Body!);
        Equal("wpc_abcd1234", body.RootElement.GetProperty("challenge_id").GetString(), "checkout resend challenge ID");
        Equal(2, body.RootElement.GetProperty("generation").GetInt32(), "checkout resend generation");
    }

    private static async Task InvoiceEmailCodeCanBeResentWithoutPartnerKeys()
    {
        var handler = new CapturingHandler();
        var client = CreateClient(handler);

        await client.Public.ResendInvoiceWalletEmailCodeAsync("link_123", "wpc_abcd1234", 1);

        Equal("/v1/invoices/checkouts/link_123/edpay-wallet/challenge/resend", handler.Path, "invoice resend route");
        Equal(null, handler.PublicKey, "invoice resend public-key omission");
        using var body = JsonDocument.Parse(handler.Body!);
        Equal(1, body.RootElement.GetProperty("generation").GetInt32(), "invoice resend generation");
    }

    private static async Task ChallengeStatusUsesPartnerReadRoute()
    {
        var handler = new CapturingHandler();
        var client = CreateClient(handler);

        await client.Payments.GetEdpayWalletChallengeAsync("pay_123", "wpc_abcd1234");

        Equal(HttpMethod.Get, handler.Method, "challenge status method");
        Equal("/v1/payments/pay_123/edpay-wallet-challenges/wpc_abcd1234", handler.Path, "challenge status route");
        Equal("pk_test_" + new string('a', 24), handler.PublicKey, "challenge status public-key header");
        Equal("sk_test_" + new string('b', 64), handler.PrivateKey, "challenge status private-key header");
    }

    private static async Task PartnerCancellationUsesDeleteBodyAndKeepsParentPaymentRoute()
    {
        var handler = new CapturingHandler();
        var client = CreateClient(handler);

        await client.Payments.CancelEdpayWalletChallengeAsync(
            "pay_123", "wpc_abcd1234", 3, "ORDER-WALLET-CANCEL-0001");

        Equal(HttpMethod.Delete, handler.Method, "partner cancellation method");
        Equal("/v1/payments/pay_123/edpay-wallet-challenges/wpc_abcd1234", handler.Path, "partner cancellation route");
        Equal("ORDER-WALLET-CANCEL-0001", handler.IdempotencyKey, "partner cancellation idempotency key");
        using var body = JsonDocument.Parse(handler.Body!);
        Equal(3, body.RootElement.GetProperty("generation").GetInt32(), "partner cancellation generation");
    }

    private static async Task InvoiceCancellationUsesPublicRouteAndOmitsPartnerKeys()
    {
        var handler = new CapturingHandler();
        var client = CreateClient(handler);

        await client.Public.CancelInvoiceWalletChallengeAsync(
            "link_123", "wpc_abcd1234", 1, "ORDER-INVOICE-CANCEL-0001");

        Equal(HttpMethod.Post, handler.Method, "invoice cancellation method");
        Equal("/v1/invoices/checkouts/link_123/edpay-wallet/challenge/cancel", handler.Path, "invoice cancellation route");
        Equal(null, handler.PublicKey, "invoice cancellation public-key omission");
        Equal(null, handler.PrivateKey, "invoice cancellation private-key omission");
        using var body = JsonDocument.Parse(handler.Body!);
        Equal("wpc_abcd1234", body.RootElement.GetProperty("challenge_id").GetString(), "invoice cancellation challenge ID");
        Equal(1, body.RootElement.GetProperty("generation").GetInt32(), "invoice cancellation generation");
    }

    private static async Task PublicChallengeSupportsQrModeWithoutAccountNumber()
    {
        var handler = new CapturingHandler();
        var client = CreateClient(handler);

        await client.Public.CreateCheckoutWalletChallengeAsync(
            "checkout_token", EdpayWalletAuthorizationMode.TotpCode, "ORDER-QR-CHALLENGE-0001");

        Equal(null, handler.PublicKey, "QR challenge public-key omission");
        using var body = JsonDocument.Parse(handler.Body!);
        Equal("totp_code", body.RootElement.GetProperty("authorization_mode").GetString(), "QR challenge mode");
        if (body.RootElement.TryGetProperty("account_number", out _))
            throw new InvalidOperationException("QR challenge must omit account_number.");
    }

    private static async Task PartnerAccountCheckoutSupportsDeviceApproval()
    {
        var handler = new CapturingHandler();
        var client = CreateClient(handler);

        await client.Payments.PrivateCheckoutEdpayWalletAccountAsync(
            "pay_123", "12345678", EdpayWalletPaymentAuthorizationMode.DeviceApproval, "ORDER-WALLET-DEVICE-0001");

        Equal("/v1/payments/pay_123/private-checkout", handler.Path, "device account checkout route");
        Equal("sk_test_" + new string('b', 64), handler.PrivateKey, "device account checkout partner authentication");
        using var body = JsonDocument.Parse(handler.Body!);
        Equal("device_approval", body.RootElement.GetProperty("authorization_mode").GetString(), "partner device approval mode");
    }

    private static async Task PartnerQrCheckoutUsesTotpMode()
    {
        var handler = new CapturingHandler();
        var client = CreateClient(handler);

        await client.Payments.PrivateCheckoutEdpayWalletQrAsync("pay_123", "ORDER-WALLET-QR-0001");

        Equal("/v1/payments/pay_123/private-checkout", handler.Path, "QR checkout route");
        using var body = JsonDocument.Parse(handler.Body!);
        Equal("edpay_wallet", body.RootElement.GetProperty("method").GetString(), "QR payment method");
        Equal("totp_code", body.RootElement.GetProperty("authorization_mode").GetString(), "QR TOTP authorization mode");
        if (body.RootElement.TryGetProperty("account_number", out _))
            throw new InvalidOperationException("QR checkout must omit account_number.");
    }

    private static void InvalidCodesAndGenerationsFailBeforeRequest()
    {
        var handler = new CapturingHandler();
        var client = CreateClient(handler);

        Throws<ArgumentException>(() => client.Public.ConfirmWalletChallengeCodeAsync(
            "wpc_abcd1234", 1, "1234", "ORDER-CODE-CONFIRM-0001"));
        Throws<ArgumentOutOfRangeException>(() => client.Payments.CancelEdpayWalletChallengeAsync(
            "pay_123", "wpc_abcd1234", 0, "ORDER-WALLET-CANCEL-0001"));
        Throws<ArgumentException>(() => client.Public.CreateInvoiceWalletChallengeAsync(
            "link_123", EdpayWalletAuthorizationMode.EmailCode, "ORDER-INVOICE-CHALLENGE-0001"));
        Equal(null, handler.Method, "invalid inputs must not issue HTTP requests");
    }

    private static EDPayClient CreateClient(CapturingHandler handler) => new EDPayClient(new EDPayOptions
    {
        PublicKey = "pk_test_" + new string('a', 24),
        PrivateKey = "sk_test_" + new string('b', 64),
        BaseUrl = "https://api.example.test"
    }, new HttpClient(handler));

    private static void Equal<T>(T expected, T actual, string label)
    {
        if (!Equals(expected, actual))
            throw new InvalidOperationException(label + ": expected '" + expected + "', got '" + actual + "'.");
    }

    private static void Throws<TException>(Action action) where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException)
        {
            return;
        }
        throw new InvalidOperationException("Expected exception " + typeof(TException).Name + ".");
    }

    private sealed class CapturingHandler : HttpMessageHandler
    {
        public HttpMethod? Method { get; private set; }
        public string? Path { get; private set; }
        public string? Body { get; private set; }
        public string? IdempotencyKey { get; private set; }
        public string? PublicKey { get; private set; }
        public string? PrivateKey { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Method = request.Method;
            Path = request.RequestUri!.PathAndQuery;
            Body = request.Content == null ? null : await request.Content.ReadAsStringAsync();
            IdempotencyKey = request.Headers.Contains("Idempotency-Key")
                ? string.Join(",", request.Headers.GetValues("Idempotency-Key"))
                : null;
            PublicKey = request.Headers.Contains("X-EDPay-Public-Key")
                ? string.Join(",", request.Headers.GetValues("X-EDPay-Public-Key"))
                : null;
            PrivateKey = request.Headers.Contains("X-EDPay-Private-Key")
                ? string.Join(",", request.Headers.GetValues("X-EDPay-Private-Key"))
                : null;
            return new HttpResponseMessage(HttpStatusCode.Accepted)
            {
                Content = new StringContent("{\"data\":{\"status\":\"pending\"}}")
            };
        }
    }
}
