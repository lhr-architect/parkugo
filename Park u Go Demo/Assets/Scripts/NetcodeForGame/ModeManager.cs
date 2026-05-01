using System;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;


namespace HelloWorld
{
    public class ModeManager: MonoBehaviour
    {
        public enum AutoStartMode
        {
            None,
            Server,
            Host,
            Client
        }

        private NetworkManager m_NetworkManager;
        public GameObject c_camManager,s_camManager;
        public GameObject UIManagers;

        public string serverIP;
        public int GamePort = 7777;
        public int TcpPort;
        public AutoStartMode autoStartMode = AutoStartMode.None;
        private bool m_EnableSimulationClient;

        void Awake()
        {
            m_NetworkManager = GetComponent<NetworkManager>();
        }

        void Start()
        {
            ApplyCommandLineArgs();

            if (Application.isBatchMode && autoStartMode == AutoStartMode.None)
            {
                autoStartMode = AutoStartMode.Server;
            }

            switch (autoStartMode)
            {
                case AutoStartMode.Server:
                    StartServerMode();
                    break;
                case AutoStartMode.Host:
                    StartHostMode();
                    break;
                case AutoStartMode.Client:
                    StartClientMode();
                    break;
            }

            if (m_EnableSimulationClient && GetComponent<MultiplayerSimulationBot>() == null)
            {
                gameObject.AddComponent<MultiplayerSimulationBot>();
            }
        }

        void OnGUI()
        {
            if (Application.isBatchMode) return;

            GUILayout.BeginArea(new Rect(10, 10, 300, 500));
            if (!m_NetworkManager.IsClient && !m_NetworkManager.IsServer)
            {
                StartButtons();
            }
            else
            {
                StatusLabels();
            }
            GUILayout.EndArea();
        }

        void StartButtons()
        {

            GUIStyle customButtonStyle = new GUIStyle(GUI.skin.button);
            customButtonStyle.fontSize = 36; // 设置为24号字体

            if (GUILayout.Button("Host", customButtonStyle, GUILayout.Width(200), GUILayout.Height(100)))
            {
                StartHostMode();
            }
            if (GUILayout.Button("Client", customButtonStyle, GUILayout.Width(200), GUILayout.Height(100)))
            {
                StartClientMode();
            }
            if (GUILayout.Button("Server", customButtonStyle, GUILayout.Width(200), GUILayout.Height(100)))
            {
                StartServerMode();
            }
        }

        public void StartHostMode()
        {
            ConfigureTransport(serverIP, true);
            m_NetworkManager.StartHost();
            HostStart();
        }

        public void StartClientMode()
        {
            ConfigureTransport(serverIP, false);
            m_NetworkManager.StartClient();
            ClientStart();
        }

        public void StartServerMode()
        {
            ConfigureTransport(serverIP, true);
            m_NetworkManager.StartServer();
            ServerStart();
        }

        void ServerStart()
        {
            var server = s_camManager.GetComponent<photoServer>();
            if (server != null)
            {
                server.enabled = true;
            }

        }

        void ClientStart()
        {
            //c_camManager.GetComponent<CameraControllerFake>().enabled = true;
            c_camManager.GetComponent<photoClient>().enabled = true;

            UIManagers.GetComponentInChildren<CameraPage2UIManager>().panel.SetActive(true);

        }

        void HostStart()
        {
            ServerStart();
            ClientStart();
        }

        void ConfigureTransport(string address, bool listenOnAllInterfaces)
        {
            var utp = (UnityTransport)m_NetworkManager.NetworkConfig.NetworkTransport;
            string targetAddress = string.IsNullOrWhiteSpace(address) ? "127.0.0.1" : address.Trim();
            ushort port = (ushort)Mathf.Clamp(GamePort, 1, 65535);

            if (listenOnAllInterfaces)
            {
                utp.SetConnectionData(targetAddress, port, "0.0.0.0");
            }
            else
            {
                utp.SetConnectionData(targetAddress, port);
            }

            Debug.Log($"Network transport configured: address={targetAddress}, gamePort={port}, tcpPort={TcpPort}, listen={(listenOnAllInterfaces ? "0.0.0.0" : "client")}");
        }

        void ApplyCommandLineArgs()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];

                if (arg == "-server" || arg == "-dedicatedServer")
                {
                    autoStartMode = AutoStartMode.Server;
                }
                else if (arg == "-host")
                {
                    autoStartMode = AutoStartMode.Host;
                }
                else if (arg == "-client")
                {
                    autoStartMode = AutoStartMode.Client;
                }
                else if (TryReadArgValue(args, ref i, "-serverIP", out string parsedServerIP))
                {
                    serverIP = parsedServerIP;
                }
                else if (TryReadArgValue(args, ref i, "-gamePort", out string parsedGamePort) && int.TryParse(parsedGamePort, out int gamePort))
                {
                    GamePort = gamePort;
                }
                else if (TryReadArgValue(args, ref i, "-tcpPort", out string parsedTcpPort) && int.TryParse(parsedTcpPort, out int tcpPort))
                {
                    TcpPort = tcpPort;
                }
                else if (arg == "-simulateClient")
                {
                    m_EnableSimulationClient = true;
                    autoStartMode = AutoStartMode.Client;
                }
            }
        }

        bool TryReadArgValue(string[] args, ref int index, string key, out string value)
        {
            string arg = args[index];
            string prefix = key + "=";
            if (arg.StartsWith(prefix, StringComparison.Ordinal))
            {
                value = arg.Substring(prefix.Length);
                return true;
            }

            if (arg == key && index + 1 < args.Length)
            {
                index++;
                value = args[index];
                return true;
            }

            value = null;
            return false;
        }

        void StatusLabels()
        {
            var mode = m_NetworkManager.IsHost ?
                "Host" : m_NetworkManager.IsServer ? "Server" : "Client";

            GUILayout.Label("Transport: " +
                m_NetworkManager.NetworkConfig.NetworkTransport.GetType().Name);
            GUILayout.Label("Mode: " + mode);
        }

    }
}
