# Contract: `IMultiplayerBridge` (Decoupled Multiplayer Adapter)

**Version**: `1.0.0`  
**Owner**: `mod/src/CoopBridge.Core/Ports/IMultiplayerBridge.cs`  
**Primary Adapter**: `mod/src/CoopBridge.Mod/Adapters/CsmReflectionBridge.cs`

This contract enforces Constitution Principle IV: `CoopBridge.Core` NEVER references CSM types
directly. All multiplayer synchronization operations go through `IMultiplayerBridge`, enabling
full TDD with fake/stub bridges and clean swapping to alternative CSM forks (e.g., Tango).

---

## 1. Interface Signature (C#)

```csharp
public interface IMultiplayerBridge
{
    bool IsAvailable(out string diagnosticMessage);
    BridgeActionResult StartHost(int port, string hostPlayerName);
    BridgeActionResult JoinHost(string hostAddress, int port, string clientPlayerName);
    BridgeActionResult Disconnect();
    bool IsConnectedOrHosting();
}
```

### `BridgeActionResult`

| Property | Type | Meaning |
| :--- | :--- | :--- |
| `Success` | `bool` | `true` if the operation succeeded or initiated cleanly. |
| `ErrorCode` | `BridgeErrorCode` | `None` on success; otherwise one of `MultiplayerModMissing`, `PortInUse`, `HostNotReady`, `ConnectionFailed`. |
| `Message` | `string` | Actionable, human-readable message safe to show in the UI badge/notice and structured log. |

---

## 2. Behavioral Guarantees

1. **No Unhandled Exceptions Across Boundary:** Adapter implementations MUST catch runtime
   reflection, socket, or CSM exceptions and translate them into `BridgeActionResult.Fail(errorCode,
   message)` with clear diagnostics (`FR-010`, `SC-005`).
2. **Idempotent `StartHost`:** Calling `StartHost` when already hosting on the same port MUST
   return `Success` without crashing or spawning duplicate servers.
3. **Non-Blocking `HostNotReady`:** When Player 2 clicks `"Join Local Co-Op"` before Player 1 has
   finished loading and hosting a city, `JoinHost` MUST return `ErrorCode = HostNotReady` with a
   clear prompt (`"Player 1 has not started hosting a city yet — load a city on Player 1 and click
   Join Local Co-Op again"`), leaving `CoopSessionCoordinator` in `ReadyToJoin`.
4. **Missing CSM Detection:** If no loaded assembly provides CSM's `MultiplayerManager` (or CSM is
   disabled), `IsAvailable` MUST return `false` with `"CSM (Cities: Skylines Multiplayer) mod is
   not installed or enabled."` within 5 seconds of startup (`SC-005`).

---

## 3. CSM Reflection Binding Specification (`CsmReflectionBridge`)

To avoid a brittle binary dependency on a single `CSM.dll` version, `CsmReflectionBridge` discovers
the loaded CSM assembly at runtime via `AppDomain.CurrentDomain.GetAssemblies()`:

- **Target Types:**
  - `CSM.Networking.MultiplayerManager` (singleton property `Instance`)
  - `CSM.Networking.Config.ServerConfig` (port, username, password=`""`, maxPlayers=`2`)
  - `CSM.Networking.Config.ClientConfig` (hostAddress=`"127.0.0.1"`, port, username, password=`""`)
- **Target Methods:**
  - `StartGameServer(ServerConfig)` (or compatible overload discovered via parameter inspection)
  - `ConnectToServer(ClientConfig)` (or compatible overload)
  - `StopEverything()` / disconnect equivalent on unload or shutdown
- **Fork Swappability:** If a community fork changes namespace or method names, only a new
  `IMultiplayerBridge` adapter (or binding table entry) is added; `CoopBridge.Core` remains
  untouched.
