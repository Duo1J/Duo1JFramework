using System;
using System.IO;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace Duo1JFramework.Net
{
    /// <summary>
    /// TCP网络通道
    /// </summary>
    public class TcpNetChannel : INetChannel
    {
        public const int MAX_MESSAGE_LENGTH = 4 * 1024 * 1024;
        public const int CONNECT_TIMEOUT = 10000;

        private readonly object connectionLock = new object();
        private readonly object sendLock = new object();
        private volatile TcpClient client;
        private volatile NetworkStream stream;

        public string ChannelId { get; private set; }

        public ENetProtocol Protocol => ENetProtocol.TCP;

        public bool IsConnected => stream != null;

        public event Action<INetChannel, byte[]> OnReceive;

        public event Action<INetChannel, Exception> OnError;

        public TcpNetChannel(string channelId)
        {
            ChannelId = channelId;
        }

        public void Connect(string host, int port)
        {
            _ = ConnectAsync(host, port);
        }

        /// <summary>
        /// 异步连接，超时时间单位为毫秒
        /// </summary>
        public async Task<bool> ConnectAsync(string host, int port, int timeout = CONNECT_TIMEOUT, CancellationToken token = default)
        {
            TcpClient connection = new TcpClient() { NoDelay = true };
            lock (connectionLock)
            {
                Close();
                client = connection;
            }

            try
            {
                using (CancellationTokenSource source = CancellationTokenSource.CreateLinkedTokenSource(token))
                {
                    source.CancelAfter(timeout);
                    using (source.Token.Register(connection.Close))
                    {
                        try
                        {
                            await connection.ConnectAsync(host, port).ConfigureAwait(false);
                        }
                        catch (Exception e) when (source.IsCancellationRequested && !token.IsCancellationRequested)
                        {
                            throw new TimeoutException("TCP连接超时", e);
                        }
                    }
                    token.ThrowIfCancellationRequested();
                }

                lock (connectionLock)
                {
                    if (client != connection)
                    {
                        return false;
                    }

                    NetworkStream input = connection.GetStream();
                    stream = input;
                    Thread thread = new Thread(() => ReceiveLoop(connection, input));
                    thread.IsBackground = true;
                    thread.Start();
                }

                return true;
            }
            catch (Exception e)
            {
                if (CloseConnection(connection) && !token.IsCancellationRequested)
                {
                    OnError?.Invoke(this, e);
                }
                return false;
            }
        }

        public void Send(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0 || bytes.Length > MAX_MESSAGE_LENGTH)
            {
                throw new ArgumentException("TCP消息长度无效", nameof(bytes));
            }

            lock (sendLock)
            {
                NetworkStream output = stream;
                if (output == null)
                {
                    throw new InvalidOperationException("TCP通道未连接");
                }

                byte[] lengthBytes = BitConverter.GetBytes(bytes.Length);
                output.Write(lengthBytes, 0, lengthBytes.Length);
                output.Write(bytes, 0, bytes.Length);
            }
        }

        public void Close()
        {
            CloseConnection(client);
        }

        private bool CloseConnection(TcpClient connection)
        {
            lock (connectionLock)
            {
                if (connection == null || client != connection)
                {
                    return false;
                }

                stream = null;
                client = null;
                connection.Close();
                return true;
            }
        }

        public void Dispose()
        {
            Close();
        }

        private void ReceiveLoop(TcpClient connection, NetworkStream input)
        {
            try
            {
                while (client == connection)
                {
                    byte[] lengthBytes = ReadExactly(input, sizeof(int));
                    if (lengthBytes == null)
                    {
                        break;
                    }

                    int length = BitConverter.ToInt32(lengthBytes, 0);
                    if (length <= 0 || length > MAX_MESSAGE_LENGTH)
                    {
                        throw new InvalidDataException($"TCP消息长度无效: {length}");
                    }

                    byte[] body = ReadExactly(input, length);
                    if (body == null || client != connection)
                    {
                        break;
                    }

                    OnReceive?.Invoke(this, body);
                }
            }
            catch (Exception e)
            {
                if (client == connection)
                {
                    OnError?.Invoke(this, e);
                }
            }
            finally
            {
                CloseConnection(connection);
            }
        }

        private static byte[] ReadExactly(NetworkStream input, int length)
        {
            byte[] buffer = new byte[length];
            int offset = 0;
            while (offset < length)
            {
                int read = input.Read(buffer, offset, length - offset);
                if (read <= 0)
                {
                    return null;
                }

                offset += read;
            }

            return buffer;
        }
    }
}
