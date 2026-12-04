using System.Net.Http;
using System.Threading.Tasks;
using System;

namespace EDPay.Sdk.Resources
{
    public class PublicResource
    {
        private readonly EDPayClient _client;
        public PublicResource(EDPayClient client) { _client = client; }
        public Task<string> ListPaymentMethodsAsync() => _client.SendPublicRequestAsync(HttpMethod.Get, "/v1/public/payment-methods");
        /// <summary>Posts the public support-chat request and returns its server-sent event stream as text.</summary>
        public Task<string> SupportChatAsync(string jsonPayload) => _client.SendPublicRequestAsync(HttpMethod.Post, "/v1/public/support/chat", jsonPayload);

        /// <summary>Starts a wallet challenge for a hosted payment token. This request never sends partner API keys.</summary>
        public Task<string> CreateCheckoutWalletChallengeAsync(string checkoutToken, EdpayWalletAuthorizationMode authorizationMode, string idempotencyKey, string? accountNumber = null)
        {
            ValidateWalletChallenge(authorizationMode, accountNumber);
            var payload = "{\"authorization_mode\":\"" + authorizationMode.ToApiValue() + "\"" + AccountNumberJson(accountNumber) + "}";
            return _client.SendPublicRequestAsync(
                HttpMethod.Post,
                $"/v1/payments/checkouts/{Uri.EscapeDataString(checkoutToken)}/edpay-wallet/challenge",
                payload,
                idempotencyKey);
        }

        /// <summary>Starts a wallet challenge for an issued invoice checkout link. This request never sends partner API keys.</summary>
        public Task<string> CreateInvoiceWalletChallengeAsync(string invoiceLinkId, EdpayWalletAuthorizationMode authorizationMode, string idempotencyKey, string? accountNumber = null)
        {
            ValidateWalletChallenge(authorizationMode, accountNumber);
            var payload = "{\"authorization_mode\":\"" + authorizationMode.ToApiValue() + "\"" + AccountNumberJson(accountNumber) + "}";
            return _client.SendPublicRequestAsync(
                HttpMethod.Post,
                $"/v1/invoices/checkouts/{Uri.EscapeDataString(invoiceLinkId)}/edpay-wallet/challenge",
                payload,
                idempotencyKey);
        }

        /// <summary>Confirms the payer-entered 8-digit EDPay Wallet code. The request never sends partner API keys.</summary>
        public Task<string> ConfirmWalletChallengeCodeAsync(string challengeId, int generation, string confirmationCode, string idempotencyKey)
        {
            ValidateChallengeId(challengeId);
            if (generation < 1) throw new ArgumentOutOfRangeException(nameof(generation), "Generation must be positive.");
            ValidateConfirmationCode(confirmationCode);
            var payload = "{\"challenge_id\":\"" + challengeId + "\",\"generation\":" + generation + ",\"confirmation_code\":\"" + confirmationCode + "\"}";
            return _client.SendPublicRequestAsync(HttpMethod.Post, "/v1/payments/edpay-wallet/confirm-code", payload, idempotencyKey);
        }

        /// <summary>Resends the email confirmation code for a hosted payment checkout.</summary>
        public Task<string> ResendCheckoutWalletEmailCodeAsync(string checkoutToken, string challengeId, int generation)
        {
            ValidateChallengeId(challengeId);
            if (generation < 1) throw new ArgumentOutOfRangeException(nameof(generation), "Generation must be positive.");
            var payload = "{\"challenge_id\":\"" + challengeId + "\",\"generation\":" + generation + "}";
            return _client.SendPublicRequestAsync(
                HttpMethod.Post,
                $"/v1/payments/checkouts/{Uri.EscapeDataString(checkoutToken)}/edpay-wallet/challenge/resend",
                payload);
        }

        /// <summary>Resends the email confirmation code for an invoice checkout link.</summary>
        public Task<string> ResendInvoiceWalletEmailCodeAsync(string invoiceLinkId, string challengeId, int generation)
        {
            ValidateChallengeId(challengeId);
            if (generation < 1) throw new ArgumentOutOfRangeException(nameof(generation), "Generation must be positive.");
            var payload = "{\"challenge_id\":\"" + challengeId + "\",\"generation\":" + generation + "}";
            return _client.SendPublicRequestAsync(
                HttpMethod.Post,
                $"/v1/invoices/checkouts/{Uri.EscapeDataString(invoiceLinkId)}/edpay-wallet/challenge/resend",
                payload);
        }

        /// <summary>Cancels a pending challenge for a hosted payment token. This does not cancel the payment.</summary>
        public Task<string> CancelCheckoutWalletChallengeAsync(string checkoutToken, string challengeId, int generation, string idempotencyKey) =>
            CancelWalletChallengeAsync($"/v1/payments/checkouts/{Uri.EscapeDataString(checkoutToken)}/edpay-wallet/challenge/cancel", challengeId, generation, idempotencyKey);

        /// <summary>Cancels a pending challenge for an invoice checkout link. This does not cancel the invoice.</summary>
        public Task<string> CancelInvoiceWalletChallengeAsync(string invoiceLinkId, string challengeId, int generation, string idempotencyKey) =>
            CancelWalletChallengeAsync($"/v1/invoices/checkouts/{Uri.EscapeDataString(invoiceLinkId)}/edpay-wallet/challenge/cancel", challengeId, generation, idempotencyKey);

        private Task<string> CancelWalletChallengeAsync(string endpoint, string challengeId, int generation, string idempotencyKey)
        {
            ValidateChallengeId(challengeId);
            if (generation < 1) throw new ArgumentOutOfRangeException(nameof(generation), "Generation must be positive.");
            var payload = "{\"challenge_id\":\"" + challengeId + "\",\"generation\":" + generation + "}";
            return _client.SendPublicRequestAsync(HttpMethod.Post, endpoint, payload, idempotencyKey);
        }

        private static string AccountNumberJson(string? accountNumber)
        {
            return accountNumber == null ? string.Empty : ",\"account_number\":\"" + accountNumber + "\"";
        }

        private static void ValidateWalletChallenge(EdpayWalletAuthorizationMode authorizationMode, string? accountNumber)
        {
            var mode = authorizationMode.ToApiValue();
            if ((mode == "email_code" || mode == "device_approval") && accountNumber == null)
                throw new ArgumentException("Account confirmation requires an EDPay account number.", nameof(accountNumber));
            if (mode == "totp_code" && accountNumber != null)
                throw new ArgumentException("QR confirmation must omit the account number.", nameof(accountNumber));
            if (accountNumber != null && (accountNumber.Length < 8 || accountNumber.Length > 16))
                throw new ArgumentException("Account number must contain 8 to 16 digits.", nameof(accountNumber));
            if (accountNumber != null)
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

        private static void ValidateConfirmationCode(string confirmationCode)
        {
            if (confirmationCode == null || confirmationCode.Length != 8)
                throw new ArgumentException("Confirmation code must contain exactly 8 digits.", nameof(confirmationCode));
            foreach (var character in confirmationCode)
                if (character < '0' || character > '9')
                    throw new ArgumentException("Confirmation code must contain exactly 8 digits.", nameof(confirmationCode));
        }
    }
}
