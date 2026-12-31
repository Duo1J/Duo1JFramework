using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace Duo1JFramework.Net
{
    /// <summary>
    /// UDP网络通道
    /// </summary>
    public class UdpNetChannel : INetChannel
    {
        private UdpClient client;

        public string ChannelId { get; private set; }

        public ENetProtocol Protocol => ENetProtocol.UDP;

        public bool IsConnected => client != null;

        public event Action<INetChannel, byte[]> OnReceive;

        public event Action<INetChannel, Exception> OnError;

        public UdpNetChannel(string channelId)
        {
            ChannelId = channelId;
        }

        public void Connect(string host, int port)
        {
            Close();

            IPAddress[] addresses = Dns.GetHostAddresses(host);
            if (addresses == null || addresses.Length <= 0)
            {
                throw new SocketException((int)SocketError.HostNotFound);
            }

            IPAddress address = addresses[0];
            UdpClient connection = new UdpClient(address.AddressFamily);
            try
            {
                connection.Connect(new IPEndPoint(address, port));
                client = connection;
                Thread thread = new Thread(() => ReceiveLoop(connection, address.AddressFamily));
                thread.IsBackground = true;
                thread.Start();
            }
            catch
            {
                client = null;
                connection.Close();
                throw;
            }
        }

        public void Send(byte[] bytes)
        {
            UdpClient connection = client;
            if (connection == null)
            {
                throw new InvalidOperationException("UDP通道未连接");
            }

            if (bytes == null || bytes.Length == 0)
            {
                throw new ArgumentException("UDP消息为空", nameof(bytes));
            }

            connection.Send(bytes, bytes.Length);
        }

        public void Close()
        {
            UdpClient connection = Interlocked.Exchange(ref client, null);
            connection?.Close();
        }

        public void Dispose()
        {
            Close();
        }

        private void ReceiveLoop(UdpClient connection, AddressFamily family)
        {
            try
            {
                IPEndPoint any = new IPEndPoint(family == AddressFamily.InterNetworkV6 ? IPAddress.IPv6Any : IPAddress.Any, 0);
                while (Volatile.Read(ref client) == connection)
                {
                    byte[] bytes = connection.Receive(ref any);
                    if (Volatile.Read(ref client) == connection && bytes != null && bytes.Length > 0)
                    {
                        OnReceive?.Invoke(this, bytes);
                    }
                }
            }
            catch (Exception e)
            {
                if (Volatile.Read(ref client) == connection)
                {
                    OnError?.Invoke(this, e);
                }
            }
            finally
            {
                Interlocked.CompareExchange(ref client, null, connection);
                connection.Close();
            }
        }
    }
}
