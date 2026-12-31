using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Duo1JFramework.Net
{
    /// <summary>
    /// 网络管理器
    /// </summary>
    public class NetManager : MonoSingleton<NetManager>
    {
        private readonly Dictionary<string, INetChannel> channels = new Dictionary<string, INetChannel>();
        private readonly Dictionary<string, ENetMessageFormat> channelFormats = new Dictionary<string, ENetMessageFormat>();
        private readonly Dictionary<ENetMessageFormat, INetMessageCodec> codecs = new Dictionary<ENetMessageFormat, INetMessageCodec>();

        private const int MAX_QUEUE_COUNT = 1024;
        private const int MAX_QUEUE_BYTES = 16 * 1024 * 1024;
        private const int MAX_DISPATCH_PER_FRAME = 64;

        private readonly Queue<(INetChannel channel, byte[] body)> receiveMessages = new Queue<(INetChannel, byte[])>();
        private readonly Queue<(INetChannel channel, Exception error)> errors = new Queue<(INetChannel, Exception)>();
        private int queuedBytes;
        private int droppedCount;

        private readonly object receiveLock = new object();
        private readonly object errorLock = new object();

        public event Action<NetMessage> OnMessageSent;
        public event Action<NetMessage> OnMessageReceived;
        public event Action<Exception> OnNetError;

        protected override void OnInit()
        {
            RegisterCodec(new JsonNetMessageCodec());

            Reg.RegisterUpdate(OnNetUpdate);
        }

        protected override void OnDispose()
        {
            Reg.UnRegisterUpdate();
            CloseAll();
            codecs.Clear();
            ClearQueue();
        }

        private void OnNetUpdate()
        {
            DispatchMessages();
            DispatchErrors();
        }

        /// <summary>
        /// 注册消息编解码器
        /// </summary>
        public void RegisterCodec(INetMessageCodec codec)
        {
            if (codec == null)
            {
                return;
            }

            codecs[codec.Format] = codec;
        }

        /// <summary>
        /// 发起TCP连接，连接完成后IsConnected为true
        /// </summary>
        public INetChannel ConnectTcp(string channelId, string host, int port, ENetMessageFormat format = ENetMessageFormat.Json)
        {
            return Connect(channelId, ENetProtocol.TCP, host, port, format);
        }

        /// <summary>
        /// 等待TCP连接完成
        /// </summary>
        public async Task<INetChannel> ConnectTcpAsync(string channelId, string host, int port, ENetMessageFormat format = ENetMessageFormat.Json,
            int timeout = TcpNetChannel.CONNECT_TIMEOUT, CancellationToken token = default)
        {
            if (token.IsCancellationRequested)
            {
                return null;
            }

            TcpNetChannel channel = RegisterChannel(channelId, ENetProtocol.TCP, format) as TcpNetChannel;
            if (channel == null)
            {
                return null;
            }

            bool connected = await channel.ConnectAsync(host, port, timeout, token);
            if (!IsCurrent(channel))
            {
                return null;
            }

            if (token.IsCancellationRequested)
            {
                Close(channelId);
                return null;
            }

            return connected ? channel : null;
        }

        /// <summary>
        /// 创建并连接UDP通道
        /// </summary>
        public INetChannel ConnectUdp(string channelId, string host, int port, ENetMessageFormat format = ENetMessageFormat.Json)
        {
            return Connect(channelId, ENetProtocol.UDP, host, port, format);
        }

        /// <summary>
        /// 创建并连接网络通道
        /// </summary>
        public INetChannel Connect(string channelId, ENetProtocol protocol, string host, int port, ENetMessageFormat format = ENetMessageFormat.Json)
        {
            INetChannel channel = RegisterChannel(channelId, protocol, format);
            if (channel == null)
            {
                return null;
            }

            try
            {
                channel.Connect(host, port);
                return channel;
            }
            catch (Exception e)
            {
                Close(channelId);
                OnNetError?.InvokeSafe(e);
                return null;
            }
        }

        private INetChannel RegisterChannel(string channelId, ENetProtocol protocol, ENetMessageFormat format)
        {
            if (string.IsNullOrEmpty(channelId))
            {
                Log.Error("网络通道Id不能为空");
                return null;
            }

            if (!codecs.ContainsKey(format))
            {
                Log.Error($"未注册网络消息编解码器：{format}");
                return null;
            }

            Close(channelId);

            INetChannel channel = CreateChannel(channelId, protocol);
            channel.OnReceive += HandleChannelReceive;
            channel.OnError += HandleChannelError;
            channels[channelId] = channel;
            channelFormats[channelId] = format;

            return channel;
        }

        /// <summary>
        /// 发送Json消息
        /// </summary>
        public void SendJson<T>(string channelId, T message)
        {
            Send(channelId, message, ENetMessageFormat.Json);
        }

        /// <summary>
        /// 发送Protobuf消息
        /// </summary>
        public void SendProtobuf<T>(string channelId, T message)
        {
            Send(channelId, message, ENetMessageFormat.Protobuf);
        }

        /// <summary>
        /// 发送指定格式消息
        /// </summary>
        public void Send<T>(string channelId, T message, ENetMessageFormat format)
        {
            if (!codecs.TryGetValue(format, out INetMessageCodec codec))
            {
                Log.Error($"未注册网络消息编解码器：{format}");
                return;
            }

            SendBytes(channelId, codec.Encode(message), format);
        }

        /// <summary>
        /// 发送原始字节消息
        /// </summary>
        public void SendBytes(string channelId, byte[] bytes)
        {
            ENetMessageFormat format = channelFormats.TryGetValue(channelId, out ENetMessageFormat value) ? value : ENetMessageFormat.Json;
            SendBytes(channelId, bytes, format);
        }

        private void SendBytes(string channelId, byte[] bytes, ENetMessageFormat format)
        {
            if (!channels.TryGetValue(channelId, out INetChannel channel))
            {
                Log.Error($"未找到网络通道：{channelId}");
                return;
            }

            if (!channel.IsConnected || bytes == null || bytes.Length == 0)
            {
                Log.Error($"通道未连接或消息为空：{channelId}");
                return;
            }

            try
            {
                channel.Send(bytes);
            }
            catch (Exception e)
            {
                HandleChannelError(channel, e);
                return;
            }
            OnMessageSent?.InvokeSafe(new NetMessage(channelId, channel.Protocol, format, bytes));
        }

        /// <summary>
        /// 将网络消息解码为指定类型
        /// </summary>
        public T Decode<T>(NetMessage message)
        {
            if (message == null)
            {
                return default(T);
            }

            if (!codecs.TryGetValue(message.Format, out INetMessageCodec codec))
            {
                Log.Error($"未注册网络消息编解码器：{message.Format}");
                return default(T);
            }

            return codec.Decode<T>(message.Body);
        }

        /// <summary>
        /// 获取通道
        /// </summary>
        public bool TryGetChannel(string channelId, out INetChannel channel)
        {
            return channels.TryGetValue(channelId, out channel);
        }

        /// <summary>
        /// 关闭通道
        /// </summary>
        public void Close(string channelId)
        {
            if (!channels.TryGetValue(channelId, out INetChannel channel))
            {
                return;
            }

            channel.OnReceive -= HandleChannelReceive;
            channel.OnError -= HandleChannelError;
            channels.Remove(channelId);
            channelFormats.Remove(channelId);
            channel.Dispose();
        }

        /// <summary>
        /// 关闭所有通道
        /// </summary>
        public void CloseAll()
        {
            List<string> channelIds = new List<string>(channels.Keys);
            for (int i = 0; i < channelIds.Count; i++)
            {
                Close(channelIds[i]);
            }
        }

        private INetChannel CreateChannel(string channelId, ENetProtocol protocol)
        {
            switch (protocol)
            {
                case ENetProtocol.TCP:
                    return new TcpNetChannel(channelId);
                case ENetProtocol.UDP:
                    return new UdpNetChannel(channelId);
                default:
                    throw new ArgumentOutOfRangeException(nameof(protocol), protocol, null);
            }
        }

        private void HandleChannelReceive(INetChannel channel, byte[] bytes)
        {
            lock (receiveLock)
            {
                if (IsDisposed)
                {
                    return;
                }

                if (receiveMessages.Count >= MAX_QUEUE_COUNT || queuedBytes + bytes.Length > MAX_QUEUE_BYTES)
                {
                    Interlocked.Increment(ref droppedCount);
                    return;
                }

                queuedBytes += bytes.Length;
                receiveMessages.Enqueue((channel, bytes));
            }
        }

        private void HandleChannelError(INetChannel channel, Exception exception)
        {
            lock (errorLock)
            {
                if (!IsDisposed && errors.Count < MAX_QUEUE_COUNT)
                {
                    errors.Enqueue((channel, exception));
                }
            }
        }

        private bool IsCurrent(INetChannel channel)
        {
            return channels.TryGetValue(channel.ChannelId, out INetChannel current) && current == channel;
        }

        private void DispatchMessages()
        {
            int dropped = Interlocked.Exchange(ref droppedCount, 0);
            if (dropped > 0)
            {
                OnNetError?.InvokeSafe(new InvalidOperationException($"网络接收队列已满，丢弃消息数: {dropped}"));
            }

            for (int i = 0; i < MAX_DISPATCH_PER_FRAME; i++)
            {
                (INetChannel channel, byte[] body) item;
                lock (receiveLock)
                {
                    if (receiveMessages.Count == 0)
                    {
                        break;
                    }

                    item = receiveMessages.Dequeue();
                    queuedBytes -= item.body.Length;
                }

                INetChannel channel = item.channel;
                if (IsCurrent(channel))
                {
                    NetMessage message = new NetMessage(channel.ChannelId, channel.Protocol, channelFormats[channel.ChannelId], item.body);
                    OnMessageReceived?.InvokeSafe(message);
                }
            }
        }

        private void DispatchErrors()
        {
            for (int i = 0; i < MAX_DISPATCH_PER_FRAME; i++)
            {
                (INetChannel channel, Exception error) item;
                lock (errorLock)
                {
                    if (errors.Count == 0)
                    {
                        break;
                    }

                    item = errors.Dequeue();
                }

                if (IsCurrent(item.channel))
                {
                    OnNetError?.InvokeSafe(item.error);
                }
            }
        }

        private void ClearQueue()
        {
            lock (receiveLock)
            {
                receiveMessages.Clear();
                queuedBytes = 0;
                droppedCount = 0;
            }

            lock (errorLock)
            {
                errors.Clear();
            }
        }
    }
}
