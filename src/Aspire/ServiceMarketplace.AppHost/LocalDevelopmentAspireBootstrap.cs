internal static class LocalDevelopmentAspireBootstrap
{
    public static void ApplyDefaults()
    {
        SetIfMissing("ASPNETCORE_URLS", "https://127.0.0.1:17128;http://127.0.0.1:15128");
        SetIfMissing("ASPIRE_ALLOW_UNSECURED_TRANSPORT", "true");
        SetIfMissing("ASPIRE_DASHBOARD_OTLP_ENDPOINT_URL", "http://127.0.0.1:18889");
        SetIfMissing("ASPIRE_DASHBOARD_OTLP_HTTP_ENDPOINT_URL", "http://127.0.0.1:18889");
        SetIfMissing("ASPIRE_RESOURCE_SERVICE_ENDPOINT_URL", "http://127.0.0.1:18888");
    }

    private static void SetIfMissing(string key, string value)
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(key)))
        {
            Environment.SetEnvironmentVariable(key, value);
        }
    }
}
