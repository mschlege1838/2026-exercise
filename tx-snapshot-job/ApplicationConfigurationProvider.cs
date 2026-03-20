using Microsoft.Extensions.Configuration;

namespace TxProcessingJob
{
    public static class ApplicationConfigurationProvider
    {
        public static IConfiguration GetConfiguration()
        {
            return new ConfigurationBuilder().AddJsonFile("appsettings.json", false, true).Build();
        }
    }
}
