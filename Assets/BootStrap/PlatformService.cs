using System;
using System.Collections.Generic;
using System.Globalization;
#if AETHERFALL_STEAM
using Steamworks;
#endif

public enum PlatformMode 
{
    LocalDevelopment,
    Steam 
}

public enum DlcAvailability 
{ 
    Available, 
    Unavailable, 
    Unknown 
}

public abstract class PlatformService : IDisposable
{
    public abstract string UserID { get; }
    public abstract string UserName { get; }
    public abstract bool IsOnline { get; }
    public abstract bool IsCloudEnabled { get; }
    public abstract void Init();
    public abstract DlcAvailability GetDlcAvailability(uint appID);
    public virtual void Tick() { }
    public virtual void Dispose() { }
}

public sealed class LocalPlatformService : PlatformService
{
    private readonly HashSet<uint> m_testDlcIDs;
    public LocalPlatformService(IEnumerable<uint> testDlcIDs)
    {
        m_testDlcIDs = new HashSet<uint>(testDlcIDs ?? Array.Empty<uint>());
    }
    public override string UserID => "TestUser";
    public override string UserName => "Local Developer";
    public override bool IsOnline => false;
    public override bool IsCloudEnabled => false;
    public override void Init() { }
    public override DlcAvailability GetDlcAvailability(uint appID) =>
        m_testDlcIDs.Contains(appID) ? DlcAvailability.Available : DlcAvailability.Unavailable;
}

#if AETHERFALL_STEAM
public sealed class SteamPlatformService : PlatformService
{
    private bool m_initialized;
    private string m_userID;
    public override string UserID => m_userID;
    public override string UserName => m_initialized ? SteamFriends.GetPersonaName() : string.Empty;
    public override bool IsOnline => m_initialized && SteamUser.BLoggedOn();
    public override bool IsCloudEnabled => m_initialized &&
        SteamRemoteStorage.IsCloudEnabledForAccount() && SteamRemoteStorage.IsCloudEnabledForApp();

    public override void Init()
    {
        if (m_initialized) return;
        if (!SteamAPI.Init())
            throw new InvalidOperationException("Steamworks initialization failed.");
        m_initialized = true;
        var steamID = SteamUser.GetSteamID();
        if (!steamID.IsValid())
        {
            Dispose();
            throw new InvalidOperationException("Invalid Steam user ID.");
        }
        m_userID = steamID.m_SteamID.ToString(CultureInfo.InvariantCulture);
    }

    public override DlcAvailability GetDlcAvailability(uint appID)
    {
        if (!m_initialized) return DlcAvailability.Unknown;
        if (SteamApps.BIsDlcInstalled(new AppId_t(appID))) return DlcAvailability.Available;
        return IsOnline ? DlcAvailability.Unavailable : DlcAvailability.Unknown;
    }

    public override void Tick()
    {
        if (m_initialized) SteamAPI.RunCallbacks();
    }
    public override void Dispose()
    {
        if (!m_initialized) return;
        m_initialized = false;
        SteamAPI.Shutdown();
    }
}
#endif
