using System;
using System.Net.Http;
using System.Threading.Tasks;

namespace EDPay.Sdk.Resources
{
    public class PaymentsResource
    {
        private readonly EDPayClient _client;
        public PaymentsResource(EDPayClient client) { _client = client; }

        public Task<string> CreateAsync(string jsonPayload, string idempotencyKey) => _client.SendRequestAsync(HttpMethod.Post, "/v1/payments", jsonPayload, idempotencyKey);
        public Task<string> PrivateCheckoutAsync(string paymentId, string jsonPayload, string idempotencyKey) => _client.SendRequestAsync(HttpMethod.Post, $"/v1/payments/{Uri.EscapeDataString(paymentId)}/private-checkout", jsonPayload, idempotencyKey);
        /// <summary>Starts an EDPay Wallet account confirmation on an existing payment.</summary>
        public Task<string> PrivateCheckoutEdpayWalletAccountAsync(string paymentId, string accountNumber, EdpayWalletPaymentAuthorizationMode authorizationMode, string idempotencyKey)
        {
            ValidateAccountNumber(accountNumber);
            if (authorizationMode == EdpayWalletPaymentAuthorizationMode.TotpCode) throw new ArgumentException("TOTP confirmation is for QR checkout and cannot include an account number.", nameof(authorizationMode));
            var mode = authorizationMode.ToApiValue();
            var payload = "{\"method\":\"edpay_wallet\",\"account_number\":\"" + accountNumber + "\",\"authorization_mode\":\"" + mode + "\"}";
            return PrivateCheckoutAsync(paymentId, payload, idempotencyKey);
        }

        /// <summary>Starts an EDPay Wallet QR challenge on an existing payment. The payer approves it with TOTP in EDPay.</summary>
        public Task<string> PrivateCheckoutEdpayWalletQrAsync(string paymentId, string idempotencyKey)
        {
            var payload = "{\"method\":\"edpay_wallet\",\"authorization_mode\":\"totp_code\"}";
            return PrivateCheckoutAsync(paymentId, payload, idempotencyKey);
        }

        /// <summary>Reads challenge and payment status after reload or retry.</summary>
        public Task<string> GetEdpayWalletChallengeAsync(string paymentId, string challengeId)
        {
            ValidateChallengeId(challengeId);
            return _client.SendRequestAsync(HttpMethod.Get, $"/v1/payments/{Uri.EscapeDataString(paymentId)}/edpay-wallet-challenges/{Uri.EscapeDataString(challengeId)}");
        }

        /// <summary>Cancels a pending EDPay Wallet challenge without cancelling the payment.</summary>
        public Task<string> CancelEdpayWalletChallengeAsync(string paymentId, string challengeId, int generation, string idempotencyKey)
        {
            ValidateChallengeId(challengeId);
            if (generation < 1) throw new ArgumentOutOfRangeException(nameof(generation), "Generation must be positive.");
            return _client.SendRequestAsync(
                HttpMethod.Delete,
                $"/v1/payments/{Uri.EscapeDataString(paymentId)}/edpay-wallet-challenges/{Uri.EscapeDataString(challengeId)}",
                "{\"generation\":" + generation + "}",
                idempotencyKey);
        }

        public Task<string> PublicCheckoutAsync(string paymentId, string jsonPayload, string idempotencyKey) => _client.SendRequestAsync(HttpMethod.Post, $"/v1/payments/{Uri.EscapeDataString(paymentId)}/public-checkout", jsonPayload, idempotencyKey);
        public Task<string> LinkCheckoutAsync(string paymentId, string jsonPayload, string idempotencyKey) => _client.SendRequestAsync(HttpMethod.Post, $"/v1/payments/{Uri.EscapeDataString(paymentId)}/link-checkout", jsonPayload, idempotencyKey);
        /// <summary>Lists executions with their checkout mode and sessions with no submission.</summary>
        public Task<string> ListCheckoutsAsync(string paymentId) => _client.SendRequestAsync(HttpMethod.Get, $"/v1/payments/{Uri.EscapeDataString(paymentId)}/checkouts");
        public Task<string> GetCheckoutAsync(string token) => _client.SendPublicRequestAsync(HttpMethod.Get, $"/v1/payments/checkouts/{Uri.EscapeDataString(token)}");
        public Task<string> SubmitCheckoutPaymentAsync(string token, string jsonPayload, string idempotencyKey) => _client.SendPublicRequestAsync(HttpMethod.Post, $"/v1/payments/checkouts/{Uri.EscapeDataString(token)}/payment", jsonPayload, idempotencyKey);
        public Task<string> RetrieveCheckoutPaymentAsync(string token) => _client.SendPublicRequestAsync(HttpMethod.Get, $"/v1/payments/checkouts/{Uri.EscapeDataString(token)}/payment");
        public Task<string> FramePolicyAsync(string token) => _client.SendPublicRequestAsync(HttpMethod.Get, $"/v1/payments/checkouts/{Uri.EscapeDataString(token)}/frame-policy");
        public Task<string> ListAsync(int limit = 50)
        {
            if (limit < 1 || limit > 100) throw new ArgumentOutOfRangeException(nameof(limit));
            return _client.SendRequestAsync(HttpMethod.Get, $"/v1/payments?limit={limit}");
        }
        public Task<string> RetrieveAsync(string paymentId) => _client.SendRequestAsync(HttpMethod.Get, $"/v1/payments/{Uri.EscapeDataString(paymentId)}");
        public Task<string> EventsAsync(string paymentId) => _client.SendRequestAsync(HttpMethod.Get, $"/v1/payments/{Uri.EscapeDataString(paymentId)}/events");

        private static void ValidateAccountNumber(string accountNumber)
        {
            if (accountNumber == null || accountNumber.Length < 8 || accountNumber.Length > 16)
                throw new ArgumentException("Account number must contain 8 to 16 digits.", nameof(accountNumber));
            foreach (var character in accountNumber)
                if (character < '0' || character > '9')
                    throw new ArgumentException("Account number must contain 8 to 16 digits.", nameof(accountNumber));
        }

        private static void ValidateChallengeId(string challengeId)
        {
            if (string.IsNullOrEmpty(challengeId) || challengeId.Length > 80)
                throw new ArgumentException("Challenge ID must contain between 1 and 80 safe characters.", nameof(challengeId));
            foreach (var character in challengeId)
                if (!((character >= 'a' && character <= 'z') || (character >= 'A' && character <= 'Z') || (character >= '0' && character <= '9')) && character != '_' && character != '-')
                    throw new ArgumentException("Challenge ID contains unsupported characters.", nameof(challengeId));
        }
    }
}
