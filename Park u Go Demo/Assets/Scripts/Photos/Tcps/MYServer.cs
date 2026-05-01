using System.Collections.Generic;
using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Text;
using System.Diagnostics;
using Unity.VisualScripting.FullSerializer;
using Unity.Netcode;


namespace OriginTcp
{

    public class MYServer
    {

        private int port = 8888;
        private bool isThreadRunning;
        private TcpListener listener;
        private readonly object imageBufferLock = new object();
        private readonly object clientsLock = new object();

        private List<PackedImg> imageBuffer = new List<PackedImg>();
        public List<PackedImg> IMAGES {  get { return imageBuffer; } }

        private List<MYClient> clientsList = new List<MYClient>();
        private Dictionary<string, MYClient> clientTcpMap = new Dictionary<string, MYClient>();


        //构造时传入Tcp端口
        public MYServer(int _port) { port = _port; }

        //服务端初始化
        public void Init()
        {
            listener = new TcpListener(IPAddress.Any, port);
            listener.Start();
            isThreadRunning = true;
            try
            {
                while (isThreadRunning)
                {
                    TcpClient client = listener.AcceptTcpClient();

                    MYClient clientInstance = new MYClient(client, this);

                    lock (clientsLock)
                    {
                        clientsList.Add(clientInstance);
                    }

                }
            }
            catch (ThreadAbortException e)
            {
                _ = e.Message;
            }

            catch (Exception ex)
            {
                _ = ex.Message;
            }
            finally
            {

            }
        }

        /// <summary>
        /// 广播：向所有客户端发送数据
        /// </summary>
        /// <param name="data"></param>
        public void Broadcast(byte[] data)
        {
            List<MYClient> clients;
            lock (clientsLock)
            {
                clients = new List<MYClient>(clientTcpMap.Values);
            }

            foreach (var client in clients)
            {
                client.Send(data);
            }

        }

        public void sendTo(string userName, byte[] data)
        {
            MYClient client = null;
            lock (clientsLock)
            {
                clientTcpMap.TryGetValue(userName, out client);
            }

            if (client != null)
            {
                client.Send(data);
            }
        }

        public void Broadcast(string data)
        {

            Broadcast(Encoding.Default.GetBytes(data));
        }




        /// <summary>
        /// 在服务器数据中添加一个PackedImg
        /// </summary>
        /// <param name="img"></param>
        public void AddImg2buffer(PackedImg img)
        {
            lock (imageBufferLock)
            {
                imageBuffer.Add(img);
            }

        }

        public bool TryTakeImage(string userName, int pid, out PackedImg image)
        {
            lock (imageBufferLock)
            {
                for (int i = 0; i < imageBuffer.Count; i++)
                {
                    PackedImg candidate = imageBuffer[i];
                    if (candidate != null && candidate.isImg(userName, pid))
                    {
                        imageBuffer.RemoveAt(i);
                        image = candidate;
                        return true;
                    }
                }
            }

            image = null;
            return false;
        }

        public bool tryAddNameToClient(string TcpRemoteEndPoiont, string userName)
        {
            lock (clientsLock)
            {
                if (clientTcpMap.ContainsKey(userName))
                {
                    return true;
                }

                foreach (var client in clientsList)
                {
                    if(client.tcpClient.Client.RemoteEndPoint.ToString().Equals(TcpRemoteEndPoiont))
                    {
                        client.userName = userName;
                        clientTcpMap[userName] = client;
                        clientsList.Remove(client);
                        return true;
                    }

                }
            }
            return false;
        }

        public void RegisterClient(MYClient client, string userName)
        {
            lock (clientsLock)
            {
                client.userName = userName;
                clientTcpMap[userName] = client;
                clientsList.Remove(client);
            }
        }



        /// <summary>
        /// 移除客户端
        /// </summary>
        /// <param name="client"></param>
        public void Remove(MYClient client)
        {
            lock (clientsLock)
            {
                if (clientsList.Contains(client))
                {
                    clientsList.Remove(client);
                }

                if (!string.IsNullOrEmpty(client.userName) && clientTcpMap.ContainsKey(client.userName))
                {
                    clientTcpMap.Remove(client.userName);
                }
            }
        }

        public void Stop()
        {
            isThreadRunning = false;
            listener?.Stop();

            List<MYClient> clientsToClose = new List<MYClient>();
            lock (clientsLock)
            {
                clientsToClose.AddRange(clientsList);
                clientsToClose.AddRange(clientTcpMap.Values);
                clientsList.Clear();
                clientTcpMap.Clear();
            }

            foreach (var client in clientsToClose)
            {
                client.Close();
            }
        }
    }


}
