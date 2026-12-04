namespace EDPay.Sdk.Resources
{
    /// <summary>Buyer authorization choices for hosted EDPay Wallet checkout.</summary>
    public enum EdpayWalletAuthorizationMode
    {
        TotpCode,
        EmailCode
    }

    /// <summary>Confirmation choices when a partner starts an EDPay Wallet payment.</summary>
    public enum EdpayWalletPaymentAuthorizationMode
    {
        TotpCode,
        EmailCode
    }

    internal static class EdpayWalletAuthorizationModeExtensions
    {
        public static string ToApiValue(this EdpayWalletAuthorizationMode mode)
        {
            switch (mode)
            {
                case EdpayWalletAuthorizationMode.TotpCode: return "totp_code";
                case EdpayWalletAuthorizationMode.EmailCode: return "email_code";
                default: throw new System.ArgumentOutOfRangeException(nameof(mode));
            }
        }

        public static string ToApiValue(this EdpayWalletPaymentAuthorizationMode mode)
        {
            switch (mode)
            {
                case EdpayWalletPaymentAuthorizationMode.TotpCode: return "totp_code";
                case EdpayWalletPaymentAuthorizationMode.EmailCode: return "email_code";
                default: throw new System.ArgumentOutOfRangeException(nameof(mode));
            }
        }
    }
}
