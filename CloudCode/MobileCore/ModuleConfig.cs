using Unity.Services.CloudCode.Apis.Extensions;
using Unity.Services.CloudCode.Core;

namespace MobileCore.CloudCode
{
    /// <summary>Registers the API clients the endpoints use.</summary>
    public class ModuleConfig : ICloudCodeSetup
    {
        public void Setup(ICloudCodeConfig config)
        {
            config.AddSecretClient();
            config.AddLeaderboardsAdminClient();
        }
    }
}
