using System;
using System.Collections;
using Unity.Netcode;
using UnityEngine;

namespace HelloWorld
{
    public class MultiplayerSimulationBot : MonoBehaviour
    {
        private string userName = "SimBot";
        private PlayerController.Party party = PlayerController.Party.RED;
        private PlayerController.Hero hero = PlayerController.Hero.hunter;
        private string attackTarget;
        private PlayerController.Party attackTargetParty = PlayerController.Party.RED;
        private float attackDelay = 8f;
        private float duration = 20f;
        private bool testPhotoTcp = true;
        private int photoPid = 9001;

        private void Start()
        {
            ApplyCommandLineArgs();
            StartCoroutine(RunSimulation());
        }

        private IEnumerator RunSimulation()
        {
            yield return new WaitUntil(() => NetworkManager.Singleton != null);
            yield return new WaitUntil(() => NetworkManager.Singleton.IsConnectedClient);
            yield return new WaitUntil(() => NetworkManager.Singleton.LocalClient != null && NetworkManager.Singleton.LocalClient.PlayerObject != null);
            yield return new WaitUntil(() => GameManager.instance != null);

            PlayerController player = NetworkManager.Singleton.LocalClient.PlayerObject.GetComponent<PlayerController>();
            player.fillPlayerUserName(userName);
            player.fillPlayerParty(party);

            Debug.Log($"SIM_RESULT connected user={userName} localClientId={NetworkManager.Singleton.LocalClientId} party={party} hero={hero}");

            if (testPhotoTcp)
            {
                photoClient.Instance?.StartTcp(userName);
            }

            GameManager.instance.addUserRpc(userName, NetworkManager.Singleton.LocalClientId, party);
            yield return new WaitForSeconds(1.5f);
            LogSnapshot("after_add_user", player);

            GameManager.instance.settleHeroRpc(userName, party, hero);
            yield return new WaitForSeconds(1.5f);
            LogSnapshot("after_settle_hero", player);

            if (testPhotoTcp)
            {
                yield return new WaitForSeconds(1f);
                LogTcpStatus();
                TrySendTinyPhotoPacket(player);
            }

            if (!string.IsNullOrWhiteSpace(attackTarget))
            {
                yield return new WaitForSeconds(attackDelay);
                Debug.Log($"SIM_RESULT attack_request killer={userName} killerParty={party} target={attackTarget} targetParty={attackTargetParty}");
                GameManager.instance.AddHurtEventRpc(party, userName, attackTargetParty, attackTarget);
            }

            float start = Time.time;
            while (Time.time - start < duration)
            {
                yield return new WaitForSeconds(2f);
                LogSnapshot("tick", player);
            }

            Debug.Log($"SIM_RESULT complete user={userName}");
            Application.Quit(0);
        }

        private void TrySendTinyPhotoPacket(PlayerController player)
        {
            if (photoClient.Instance == null || !photoClient.Instance.IsTcpConnected)
            {
                Debug.LogWarning($"SIM_RESULT photo_send_skipped user={userName} reason=tcp_not_connected");
                return;
            }

            byte[] tinyPngHeader = new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 };
            Vector2 position = player.GetPosition();
            PackedImg packet = new PackedImg(userName, tinyPngHeader, 1, 1, photoPid, position.x, position.y);
            photoClient.Instance.SendImg2Server(packet);
            photoClient.Instance.AddImgRpc(userName, photoPid, "博雅塔", 0, party);
            Debug.Log($"SIM_RESULT photo_packet_sent user={userName} pid={photoPid}");
        }

        private void LogTcpStatus()
        {
            bool connected = photoClient.Instance != null && photoClient.Instance.IsTcpConnected;
            bool registered = photoClient.Instance != null && photoClient.Instance.IsTcpNameRegistered;
            Debug.Log($"SIM_RESULT tcp_status user={userName} connected={connected} registered={registered}");
        }

        private void LogSnapshot(string phase, PlayerController player)
        {
            GameManager gm = GameManager.instance;
            Debug.Log(
                $"SIM_RESULT {phase} user={userName} red={gm.redPartyCnt.Value} blue={gm.bluePartyCnt.Value} " +
                $"redSure={gm.redSureCnt.Value} blueSure={gm.blueSureCnt.Value} redScore={gm.redSummary.Value} blueScore={gm.blueSummary.Value} " +
                $"localParty={player.party.Value} localHero={player.hero.Value} localHealth={player.health.Value} " +
                $"players={FindObjectsOfType<PlayerController>().Length}");
        }

        private void ApplyCommandLineArgs()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (TryReadArgValue(args, ref i, "-simUser", out string parsedUser))
                {
                    userName = parsedUser;
                }
                else if (TryReadArgValue(args, ref i, "-simParty", out string parsedParty) &&
                    Enum.TryParse(parsedParty, true, out PlayerController.Party parsedPartyValue))
                {
                    party = parsedPartyValue;
                }
                else if (TryReadArgValue(args, ref i, "-simHero", out string parsedHero) &&
                    Enum.TryParse(parsedHero, true, out PlayerController.Hero parsedHeroValue))
                {
                    hero = parsedHeroValue;
                }
                else if (TryReadArgValue(args, ref i, "-simAttackTarget", out string parsedTarget))
                {
                    attackTarget = parsedTarget;
                }
                else if (TryReadArgValue(args, ref i, "-simAttackTargetParty", out string parsedTargetParty) &&
                    Enum.TryParse(parsedTargetParty, true, out PlayerController.Party parsedTargetPartyValue))
                {
                    attackTargetParty = parsedTargetPartyValue;
                }
                else if (TryReadArgValue(args, ref i, "-simAttackDelay", out string parsedAttackDelay) &&
                    float.TryParse(parsedAttackDelay, out float parsedAttackDelayValue))
                {
                    attackDelay = parsedAttackDelayValue;
                }
                else if (TryReadArgValue(args, ref i, "-simDuration", out string parsedDuration) &&
                    float.TryParse(parsedDuration, out float parsedDurationValue))
                {
                    duration = parsedDurationValue;
                }
                else if (args[i] == "-simNoPhotoTcp")
                {
                    testPhotoTcp = false;
                }
            }
        }

        private bool TryReadArgValue(string[] args, ref int index, string key, out string value)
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
    }
}
