using System;
using System.Collections.Generic;
using System.Linq;
using Impostor.Api.Games;
using Impostor.Api.Innersloth;
using Impostor.Api.Net.Manager;
using Microsoft.Extensions.Logging;

namespace Impostor.Server.Net.Manager;

using CompatibilityGroup = ICompatibilityManager.CompatibilityGroup;
using VersionCompareResult = ICompatibilityManager.VersionCompareResult;

internal class CompatibilityManager : ICompatibilityManager
{
    private static readonly CompatibilityGroup[] DefaultSupportedVersions =
    {
        new[]
        {
            new GameVersion(2024, 3, 1), // 2024.6.18
            new GameVersion(2024, 4, 1), // 2024.8.13
            new GameVersion(2024, 4, 2), // 2024.9.4
            new GameVersion(2024, 8, 10), // 2024.10.29
        },
        new[]
        {
            new GameVersion(2024, 8, 11), // 16.0.0 (2025-03-25)
        },
        new[]
        {
            new GameVersion(2025, 4, 15), // 16.0.5 (2025-05-20) & 16.1.0 (2025-06-10)
        },
        new[]
        {
            new GameVersion(2025, 7, 15), // 17.0.0 (2025-09-09)
            new GameVersion(2025, 9, 12), // 17.0.1 (2025-10-14)
            new GameVersion(2025, 10, 9), // 17.1   (2025-11-18)
            new GameVersion(2025, 11, 6), // 17.1.1 (2025-12-03, mobile only)
            new GameVersion(2025, 12, 8), // 17.1.2 (2025-12-11, mobile only)
            new GameVersion(2025, 11, 5), // 17.2   (2026-02-17, build 6630, not a typo, Innersloth went backwards)
            new GameVersion(2026, 1, 22), // 17.2   (2026-02-19, build 6686, hotfix)
            new GameVersion(2026, 2, 2),  // 17.2.2 (2026-03-17, build 6768)
            new GameVersion(2026, 1, 12), // 17.3   (2026-03-31, build 6803)
            new GameVersion(2026, 3, 17), // 17.3.1 (2026-04-08, build 6841, mobile only)
            new GameVersion(2026, 3, 18), // 17.4   (2026-06-05, build 7044, pc only)
            new GameVersion(2026, 4, 23), // 17.4   (2026-06-05, build 7045, mobile only)
        },
        new[]
        {
            new GameVersion(2026, 7, 15), // 18.0   (2026-08-18, build 7238, pc only)
            new GameVersion(2026, 7, 16), // 18.0   (2026-08-18, build 7238, mobile only)
        },
        new[]
        {
            new GameVersion(2026, 7, 20), // 19.0   (2026-09-29, build 7489, pc only)
            new GameVersion(2026, 7, 21), // 19.0   (2026-09-29, build 7492, mobile only)
            new GameVersion(2026, 9, 11), // 19.0.1 (2026-11-03, build 7616, mobile only) & 19.1 (2026-12-02, build 7794, mobile only)
            new GameVersion(2026, 8, 17), // 19.1   (2026-12-02, build 7784, pc only)
        },
    };

    private readonly List<CompatibilityGroup> _compatibilityGroups = new();
    private readonly Dictionary<GameVersion, CompatibilityGroup> _supportMap = new();
    private readonly ILogger<CompatibilityManager> _logger;
    private GameVersion _lowestVersionSupported = new(int.MaxValue);
    private GameVersion _highestVersionSupported = new(0);

    public CompatibilityManager(ILogger<CompatibilityManager> logger) : this(logger, DefaultSupportedVersions)
    {
    }

    internal CompatibilityManager(ILogger<CompatibilityManager> logger, IEnumerable<CompatibilityGroup> defaultSupportedVersions)
    {
        _logger = logger;

        foreach (var compatibilityGroup in defaultSupportedVersions)
        {
            AddCompatibilityGroup(compatibilityGroup);
        }
    }

    public IEnumerable<CompatibilityGroup> CompatibilityGroups => _compatibilityGroups;

    private CompatibilityGroup? TryGetCompatibilityGroup(GameVersion clientVersion)
    {
        // Innersloth servers allow disabling server authority by incrementing the version revision by 25.
        // We should allow crossplay between client versions with this flag set and those without.
        clientVersion = clientVersion.Normalize();

        if (_supportMap.TryGetValue(clientVersion, out var compatibilityGroup))
        {
            return compatibilityGroup;
        }

        return null;
    }

    private CompatibilityGroup GetCompatibilityGroupOrDefault(GameVersion clientVersion)
    {
        // If the compatibility group is not defined, we assume it is not compatible with anything else than itself
        return TryGetCompatibilityGroup(clientVersion) ?? new CompatibilityGroup(new[] { clientVersion.Normalize() });
    }

    public VersionCompareResult CanConnectToServer(GameVersion clientVersion)
    {
        if (this.TryGetCompatibilityGroup(clientVersion) != null)
        {
            return VersionCompareResult.Compatible;
        }

        if (clientVersion < _lowestVersionSupported)
        {
            return VersionCompareResult.ClientTooOld;
        }

        if (clientVersion > _highestVersionSupported)
        {
            return VersionCompareResult.ServerTooOld;
        }

        return VersionCompareResult.Unknown;
    }

    public GameJoinError CanJoinGame(GameVersion hostVersion, GameVersion clientVersion)
    {
        if (hostVersion == clientVersion)
        {
            // Optimize a common case: a player on version X should always be able to join version X
            return GameJoinError.None;
        }

        var hostCompatGroup = GetCompatibilityGroupOrDefault(hostVersion);
        var playerCompatGroup = GetCompatibilityGroupOrDefault(clientVersion);

        if (hostCompatGroup != playerCompatGroup)
        {
            return clientVersion < hostVersion
                ? GameJoinError.ClientOutdated
                : GameJoinError.ClientTooNew;
        }

        return GameJoinError.None;
    }

    void ICompatibilityManager.AddCompatibilityGroup(CompatibilityGroup compatibilityGroup)
    {
        _logger.LogWarning($"{nameof(AddCompatibilityGroup)} was called by a plugin, this can create unexpected issues. Please proceed carefully");

        AddCompatibilityGroup(compatibilityGroup);
    }

    void ICompatibilityManager.AddSupportedVersion(CompatibilityGroup compatibilityGroup, GameVersion gameVersion)
    {
        _logger.LogWarning($"{nameof(AddSupportedVersion)} was called by a plugin, this can create unexpected issues. Please proceed carefully");

        if (compatibilityGroup.GameVersions.Contains(gameVersion))
        {
            return;
        }

        AddSupportedVersion(compatibilityGroup, gameVersion, true);
    }

    private void AddCompatibilityGroup(CompatibilityGroup compatibilityGroup)
    {
        foreach (var gameVersion in compatibilityGroup.GameVersions)
        {
            if (_supportMap.ContainsKey(gameVersion))
            {
                throw new InvalidOperationException($"Can't add this compatibility group because one if its versions ({gameVersion}) is already added");
            }
        }

        _compatibilityGroups.Add(compatibilityGroup);

        foreach (var gameVersion in compatibilityGroup.GameVersions)
        {
            AddSupportedVersion(compatibilityGroup, gameVersion, false);
        }
    }

    private void AddSupportedVersion(CompatibilityGroup compatibilityGroup, GameVersion gameVersion, bool addToGroup)
    {
        if (!_compatibilityGroups.Contains(compatibilityGroup))
        {
            throw new InvalidOperationException("You have to add the compatibility group first");
        }

        if (_supportMap.ContainsKey(gameVersion))
        {
            throw new InvalidOperationException("Can't add this game version because it's already in another compatibility group");
        }

        if (addToGroup)
        {
            compatibilityGroup.Add(gameVersion);
        }

        _supportMap.Add(gameVersion, compatibilityGroup);

        if (gameVersion < _lowestVersionSupported)
        {
            _lowestVersionSupported = gameVersion;
        }

        if (gameVersion > _highestVersionSupported)
        {
            _highestVersionSupported = gameVersion;
        }
    }

    public bool RemoveSupportedVersion(GameVersion removedVersion)
    {
        if (_supportMap.Remove(removedVersion, out var compatibilityGroup))
        {
            if (!compatibilityGroup.Remove(removedVersion))
            {
                throw new InvalidOperationException("Removed the version from the support map but it was missing from it's compatibility group");
            }

            if (!compatibilityGroup.GameVersions.Any())
            {
                _compatibilityGroups.Remove(compatibilityGroup);
            }

            return true;
        }

        return false;
    }
}
