using Microsoft.Extensions.Configuration;

namespace TxProcessingJob
{
    /// <summary>
    /// Convenience utility for loading <c>appsettings.json</c>.
    /// </summary>
    public static class ApplicationConfigurationProvider
    {

        /// <summary>
        /// Read <c>appsettings.json</c>.
        /// </summary>
        /// <returns>Application configuration.</returns>
        public static IConfiguration GetConfiguration()
        {
            return new ConfigurationBuilder().AddJsonFile("appsettings.json", false, true).Build();
        }
    }
}
