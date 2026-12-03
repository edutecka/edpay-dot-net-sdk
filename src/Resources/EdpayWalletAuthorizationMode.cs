namespace EDPay.Sdk.Resources
{
    /// <summary>Buyer authorization choices for hosted EDPay Wallet checkout.</summary>
    public enum EdpayWalletAuthorizationMode
    {
        PanelCode,
        DeviceApproval,
        EmailCode
    }

    /// <summary>Confirmation choices when a partner starts an EDPay Wallet payment.</summary>
    public enum EdpayWalletPaymentAuthorizationMode
    {
        DeviceApproval,
        EmailCode
    }

    internal static class EdpayWalletAuthorizationModeExtensions
    {
        public static string ToApiValue(this EdpayWalletAuthorizationMode mode)
        {
            switch (mode)
            {
                case EdpayWalletAuthorizationMode.PanelCode: return "panel_code";
                case EdpayWalletAuthorizationMode.DeviceApproval: return "device_approval";
                case EdpayWalletAuthorizationMode.EmailCode: return "email_code";
                default: throw new System.ArgumentOutOfRangeException(nameof(mode));
            }
        }

        public static string ToApiValue(this EdpayWalletPaymentAuthorizationMode mode)
        {
            switch (mode)
            {
                case EdpayWalletPaymentAuthorizationMode.DeviceApproval: return "device_approval";
                case EdpayWalletPaymentAuthorizationMode.EmailCode: return "email_code";
                default: throw new System.ArgumentOutOfRangeException(nameof(mode));
            }
        }
    }
}
