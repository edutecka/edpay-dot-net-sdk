namespace EDPay.Sdk.Resources
{
    /// <summary>Buyer authorization choices for hosted EDPay Wallet checkout.</summary>
    public enum EdpayWalletAuthorizationMode
    {
        TotpCode,
        EmailCode,
        DeviceApproval
    }

    /// <summary>Confirmation choices when a partner starts an EDPay Wallet payment.</summary>
    public enum EdpayWalletPaymentAuthorizationMode
    {
        TotpCode,
        EmailCode,
        DeviceApproval
    }

    internal static class EdpayWalletAuthorizationModeExtensions
    {
        public static string ToApiValue(this EdpayWalletAuthorizationMode mode)
        {
            switch (mode)
            {
                case EdpayWalletAuthorizationMode.TotpCode: return "totp_code";
                case EdpayWalletAuthorizationMode.EmailCode: return "email_code";
                case EdpayWalletAuthorizationMode.DeviceApproval: return "device_approval";
                default: throw new System.ArgumentOutOfRangeException(nameof(mode));
            }
        }

        public static string ToApiValue(this EdpayWalletPaymentAuthorizationMode mode)
        {
            switch (mode)
            {
                case EdpayWalletPaymentAuthorizationMode.TotpCode: return "totp_code";
                case EdpayWalletPaymentAuthorizationMode.EmailCode: return "email_code";
                case EdpayWalletPaymentAuthorizationMode.DeviceApproval: return "device_approval";
                default: throw new System.ArgumentOutOfRangeException(nameof(mode));
            }
        }
    }
}
