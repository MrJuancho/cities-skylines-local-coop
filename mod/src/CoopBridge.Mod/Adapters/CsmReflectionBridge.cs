using System;
using System.Net.Sockets;
using System.Reflection;
using CoopBridge.Core.Domain;
using CoopBridge.Core.Ports;
using CoopBridge.Core.Services;

namespace CoopBridge.Mod.Adapters
{
    public sealed class CsmReflectionBridge : IMultiplayerBridge
    {
        private const string ManagerTypeName = "CSM.Networking.MultiplayerManager";
        private const string ServerConfigTypeName = "CSM.Networking.Config.ServerConfig";
        private const string ClientConfigTypeName = "CSM.Networking.Config.ClientConfig";

        private Type _managerType;
        private Type _serverConfigType;
        private Type _clientConfigType;
        private bool _connectedOrHosting;

        public bool IsAvailable(out string diagnosticMessage)
        {
            if (TryResolveCsmTypes())
            {
                diagnosticMessage = string.Empty;
                return true;
            }

            diagnosticMessage = CoopSessionCoordinator.DefaultCsmMissingMessage;
            return false;
        }

        public BridgeActionResult StartHost(int port, string hostPlayerName)
        {
            string diagnostic;
            if (!IsAvailable(out diagnostic))
            {
                return BridgeActionResult.Fail(BridgeErrorCode.MultiplayerModMissing, diagnostic);
            }

            if (_connectedOrHosting)
            {
                return BridgeActionResult.Ok("Already hosting local CSM session.");
            }

            try
            {
                object manager = GetManagerInstance();
                object config = BuildConfig(_serverConfigType, new object[] { port, hostPlayerName, string.Empty, 2 });
                InvokeMethod(manager, "StartGameServer", config);
                _connectedOrHosting = true;
                return BridgeActionResult.Ok("CSM host started on 127.0.0.1:" + port);
            }
            catch (Exception ex)
            {
                Exception root = UnwrapException(ex);
                if (IsPortInUseError(root))
                {
                    return BridgeActionResult.Fail(
                        BridgeErrorCode.PortInUse,
                        "Local CSM port " + port + " is already in use. Choose another port in Nucleus Co-Op options.");
                }

                return BridgeActionResult.Fail(
                    BridgeErrorCode.ConnectionFailed,
                    "Failed to start CSM host: " + root.Message);
            }
        }

        public BridgeActionResult JoinHost(string hostAddress, int port, string clientPlayerName)
        {
            string diagnostic;
            if (!IsAvailable(out diagnostic))
            {
                return BridgeActionResult.Fail(BridgeErrorCode.MultiplayerModMissing, diagnostic);
            }

            try
            {
                object manager = GetManagerInstance();
                object config = BuildConfig(_clientConfigType, new object[] { hostAddress, port, clientPlayerName, string.Empty });
                object outcome = InvokeMethod(manager, "ConnectToServer", config);

                if (outcome is bool && !(bool)outcome)
                {
                    return BridgeActionResult.Fail(
                        BridgeErrorCode.HostNotReady,
                        CoopSessionCoordinator.DefaultHostNotReadyMessage);
                }

                _connectedOrHosting = true;
                return BridgeActionResult.Ok("Connected to CSM host at " + hostAddress + ":" + port);
            }
            catch (Exception ex)
            {
                Exception root = UnwrapException(ex);
                if (IsHostNotReadyError(root))
                {
                    return BridgeActionResult.Fail(
                        BridgeErrorCode.HostNotReady,
                        CoopSessionCoordinator.DefaultHostNotReadyMessage);
                }

                return BridgeActionResult.Fail(
                    BridgeErrorCode.ConnectionFailed,
                    "Failed to join CSM host: " + root.Message);
            }
        }

        public BridgeActionResult Disconnect()
        {
            try
            {
                if (_managerType != null)
                {
                    object manager = GetManagerInstance();
                    MethodInfo stop = _managerType.GetMethod("StopEverything", BindingFlags.Instance | BindingFlags.Public);
                    if (stop != null)
                    {
                        stop.Invoke(manager, null);
                    }
                }

                _connectedOrHosting = false;
                return BridgeActionResult.Ok("Disconnected from CSM.");
            }
            catch (Exception ex)
            {
                _connectedOrHosting = false;
                return BridgeActionResult.Fail(
                    BridgeErrorCode.ConnectionFailed,
                    "Error while disconnecting CSM: " + UnwrapException(ex).Message);
            }
        }

        public bool IsConnectedOrHosting()
        {
            return _connectedOrHosting;
        }

        private bool TryResolveCsmTypes()
        {
            if (_managerType != null && _serverConfigType != null && _clientConfigType != null)
            {
                return true;
            }

            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                Type manager = assemblies[i].GetType(ManagerTypeName, false);
                if (manager == null) continue;

                _managerType = manager;
                _serverConfigType = assemblies[i].GetType(ServerConfigTypeName, false);
                _clientConfigType = assemblies[i].GetType(ClientConfigTypeName, false);
                return _serverConfigType != null && _clientConfigType != null;
            }

            return false;
        }

        private object GetManagerInstance()
        {
            PropertyInfo instanceProp = _managerType.GetProperty("Instance", BindingFlags.Static | BindingFlags.Public);
            if (instanceProp == null)
            {
                throw new InvalidOperationException("CSM MultiplayerManager.Instance property not found.");
            }

            object instance = instanceProp.GetValue(null, null);
            if (instance == null)
            {
                throw new InvalidOperationException("CSM MultiplayerManager.Instance is null.");
            }

            return instance;
        }

        private static object BuildConfig(Type configType, object[] candidateArgs)
        {
            ConstructorInfo[] ctors = configType.GetConstructors(BindingFlags.Instance | BindingFlags.Public);
            for (int i = 0; i < ctors.Length; i++)
            {
                ParameterInfo[] parameters = ctors[i].GetParameters();
                if (parameters.Length <= candidateArgs.Length)
                {
                    object[] slice = new object[parameters.Length];
                    Array.Copy(candidateArgs, slice, parameters.Length);
                    try
                    {
                        return ctors[i].Invoke(slice);
                    }
                    catch
                    {
                        // Try next constructor overload.
                    }
                }
            }

            return Activator.CreateInstance(configType);
        }

        private static object InvokeMethod(object target, string methodName, object configArg)
        {
            MethodInfo method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.Public,
                null,
                new[] { configArg.GetType() },
                null);

            if (method == null)
            {
                method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public);
            }

            if (method == null)
            {
                throw new MissingMethodException(target.GetType().FullName, methodName);
            }

            ParameterInfo[] parameters = method.GetParameters();
            object[] args = parameters.Length == 1 ? new[] { configArg } : new object[0];
            return method.Invoke(target, args);
        }

        private static Exception UnwrapException(Exception ex)
        {
            TargetInvocationException tie = ex as TargetInvocationException;
            return tie != null && tie.InnerException != null ? tie.InnerException : ex;
        }

        private static bool IsPortInUseError(Exception ex)
        {
            SocketException socketEx = ex as SocketException;
            if (socketEx != null && socketEx.SocketErrorCode == SocketError.AddressAlreadyInUse)
            {
                return true;
            }

            string msg = ex.Message ?? string.Empty;
            return msg.IndexOf("in use", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool IsHostNotReadyError(Exception ex)
        {
            SocketException socketEx = ex as SocketException;
            if (socketEx != null
                && (socketEx.SocketErrorCode == SocketError.ConnectionRefused
                    || socketEx.SocketErrorCode == SocketError.TimedOut))
            {
                return true;
            }

            string msg = ex.Message ?? string.Empty;
            return msg.IndexOf("refused", StringComparison.OrdinalIgnoreCase) >= 0
                || msg.IndexOf("timeout", StringComparison.OrdinalIgnoreCase) >= 0
                || msg.IndexOf("not running", StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
