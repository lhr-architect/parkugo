using System.Text;
using System.Net.Sockets;
using System.Threading;
using System;


namespace OriginTcp
{
    public class MYClient
    {
        private MYServer server;
        public string userName;
        public TcpClient tcpClient;
        private NetworkStream stream;
        private Thread readThread;
        private bool isRunning = true;

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="tcpClient"></param>
        /// <param name="server"></param>
        public MYClient(TcpClient tcpClient, MYServer server)
        {

            this.server = server;
            this.tcpClient = tcpClient;
            stream = tcpClient.GetStream();
            //启动线程 读取数据
            readThread = new Thread(ReadImageThread);
            readThread.IsBackground = true;
            readThread.Start();
        }
        private void ReadImageThread()
        {
            try
            {
                byte[] buffer = new byte[1024 * 1024];
                int bytesRead;

                while (isRunning && (bytesRead = stream.Read(buffer, 0, buffer.Length)) != 0)
                {
                    PackedImg packet = PackedImg.decode2Class(buffer);
                    if (packet.pid == -1)
                    {
                        server.RegisterClient(this, packet.userName);
                        continue;
                    }

                    server.AddImg2buffer(packet);
                }

            }
            catch (Exception error)
            {
                Console.WriteLine(error.ToString());
            }
            finally
            {
                server.Remove(this);
            }
        }

        /// <summary>
        /// 发送数据
        /// </summary>
        /// <param name="data"></param>
        public void Send(byte[] data)
        {
            //Debug.Log($"Server to boradcast {PackedImg.decode2Class(data).ToString()}");
            stream.Write(data, 0, data.Length);
        }

        public void Send(string str)
        {
            byte[] buffer =  Encoding.Default.GetBytes(str);
            stream.Write(buffer, 0, buffer.Length);
        }

        public void Close()
        {
            isRunning = false;
            stream?.Close();
            tcpClient?.Close();
            if (readThread != null && readThread.IsAlive)
            {
                readThread.Join(200);
            }
        }
    }
}
