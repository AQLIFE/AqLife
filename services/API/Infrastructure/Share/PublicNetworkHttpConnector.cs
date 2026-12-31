using System.Net;
using System.Net.Sockets;

namespace AqLife.Infrastructure.Share;

/// <summary>
/// Pins outbound HTTP connections to DNS answers that are globally routable.
/// Every new connection performs a fresh DNS lookup and validates every returned address.
/// </summary>
public static class PublicNetworkHttpConnector
{
    public static SocketsHttpHandler CreateHandler()
    {
        return new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            UseProxy = false,
            AutomaticDecompression = DecompressionMethods.GZip
                | DecompressionMethods.Deflate
                | DecompressionMethods.Brotli,
            ConnectTimeout = TimeSpan.FromSeconds(5),
            PooledConnectionLifetime = TimeSpan.FromMinutes(2),
            ConnectCallback = ConnectToPublicAddressAsync
        };
    }

    private static async ValueTask<Stream> ConnectToPublicAddressAsync(
        SocketsHttpConnectionContext context,
        CancellationToken cancellationToken)
    {
        var host = context.DnsEndPoint.Host;
        IPAddress[] addresses;

        if (IPAddress.TryParse(host, out var literal))
        {
            addresses = [literal];
        }
        else
        {
            addresses = await Dns.GetHostAddressesAsync(host, cancellationToken);
        }

        if (addresses.Length == 0 || addresses.Any(address => !IsGloballyRoutable(address)))
            throw new HttpRequestException("目标主机解析到了非公网 IP 地址，已阻止请求。");

        Exception? lastError = null;
        foreach (var address in addresses)
        {
            var socket = new Socket(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp)
            {
                NoDelay = true
            };

            try
            {
                await socket.ConnectAsync(new IPEndPoint(address, context.DnsEndPoint.Port), cancellationToken);
                return new NetworkStream(socket, ownsSocket: true);
            }
            catch (Exception ex) when (ex is SocketException or OperationCanceledException)
            {
                socket.Dispose();
                lastError = ex;
                if (ex is OperationCanceledException) throw;
            }
        }

        throw new HttpRequestException("无法连接到已验证的公网地址。", lastError);
    }

    private static bool IsGloballyRoutable(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
            address = address.MapToIPv4();

        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            if (IPAddress.IsLoopback(address) || address.IsIPv6LinkLocal
                || address.IsIPv6SiteLocal || address.IsIPv6Multicast
                || address.IsIPv6Teredo || address.IsIPv6UniqueLocal)
                return false;

            var bytes = address.GetAddressBytes();
            // Only accept global-unicast 2000::/3. This excludes unspecified,
            // loopback, link-local, ULA, multicast and IPv4-compatible ranges.
            if ((bytes[0] & 0xE0) != 0x20
                || bytes[0] == 0x3F && bytes[1] == 0xFF)
                return false;

            // Exclude documentation, benchmarking, 6to4 and Teredo transition ranges.
            if (bytes[0] == 0x20 && bytes[1] == 0x01
                && (bytes[2] <= 0x01 || bytes[2] == 0x0D && bytes[3] == 0xB8))
                return false;
            if (bytes[0] == 0x20 && bytes[1] == 0x02)
                return false;

            return true;
        }

        if (address.AddressFamily != AddressFamily.InterNetwork)
            return false;

        var ip = address.GetAddressBytes();
        var a = ip[0];
        var b = ip[1];
        var c = ip[2];

        if (a == 0 || a == 10 || a == 127 || a >= 224)
            return false;
        if (a == 100 && b is >= 64 and <= 127)
            return false;
        if (a == 169 && b == 254)
            return false;
        if (a == 172 && b is >= 16 and <= 31)
            return false;
        if (a == 192 && b == 168)
            return false;
        if (a == 192 && b == 0 && (c == 0 || c == 2))
            return false;
        if (a == 192 && b == 88 && c == 99)
            return false;
        if (a == 198 && (b == 18 || b == 19 || b == 51 && c == 100))
            return false;
        if (a == 203 && b == 0 && c == 113)
            return false;

        return true;
    }
}
