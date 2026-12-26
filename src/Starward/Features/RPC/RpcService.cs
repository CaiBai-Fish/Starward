using Grpc.Core;
using Grpc.Net.Client;
using Starward.GameInstall;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace Starward.Features.RPC;

internal static class RpcService
{

    public const string StartupMagic = "zb8L3ShgFjeyDxeA";

    public static string PipeName => $"Starward.RPC/{Process.GetCurrentProcess().SessionId}/{AppConfig.AppVersion}";

    public static string Authorization => field ??= RandomNumberGenerator.GetHexString(16);

    /// <summary>
    /// 等待 RPC 服务就绪的最长时间。
    /// </summary>
    private static readonly TimeSpan RpcServerStartupTimeout = TimeSpan.FromSeconds(180);


    public static bool CheckRpcServerRunning()
    {
        var instance = App.FindInstanceForKey("Starward.RPC");
        return instance is not null && !instance.IsCurrent;
    }



    //public static async Task<RpcServerInfo> GetRpcServerInfoAsync(DateTime deadline)
    //{
    //    var client = CreateRpcClient<Env.EnvClient>();
    //    return await client.GetRpcServerInfoAsync(new EmptyMessage(), deadline: deadline);
    //}




    /// <summary>
    /// 确保 RPC 服务正在运行并且已经开始接受请求。
    /// 仅在用户取消管理员权限请求时返回 false；等待服务就绪超时会抛出 <see cref="TimeoutException"/>。
    /// </summary>
    /// <returns></returns>
    public static async Task<bool> EnsureRpcServerRunningAsync(CancellationToken cancellationToken = default)
    {
        const int ERROR_CANCELLED = 0x000004C7;
        try
        {
            if (!CheckRpcServerRunning())
            {
                // Process.Start 会同步等待 UAC 确认，放到后台线程避免阻塞 UI 线程。
                await Task.Run(() =>
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = AppConfig.StarwardExecutePath,
                        Verb = "runas",
                        UseShellExecute = true,
                        CreateNoWindow = true,
                        Arguments = $"rpc {StartupMagic} {Environment.ProcessId} {Authorization}",
                    });
                }, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == ERROR_CANCELLED)
        {
            return false;
        }
        await WaitRpcServerReadyAsync(cancellationToken).ConfigureAwait(false);
        return true;
    }


    /// <summary>
    /// 等待 RPC 服务开始监听。子进程启动后需要一段时间初始化，
    /// 就绪前发起的业务调用会一直等待连接，直到客户端超时。
    /// </summary>
    private static async Task WaitRpcServerReadyAsync(CancellationToken cancellationToken)
    {
        var client = CreateRpcClient<GameInstaller.GameInstallerClient>();
        var stopwatch = Stopwatch.StartNew();
        long lastLogElapsed = -5000;
        Exception? lastError = null;
        while (stopwatch.Elapsed < RpcServerStartupTimeout)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                await client.GetRateLimiterAsync(new EmptyMessage(), deadline: DateTime.UtcNow.AddSeconds(2), cancellationToken: cancellationToken).ConfigureAwait(false);
                Serilog.Log.Information("RPC server is ready after {Elapsed} ms.", stopwatch.ElapsedMilliseconds);
                return;
            }
            catch (RpcException ex) when (ex.StatusCode is StatusCode.Unavailable or StatusCode.DeadlineExceeded or StatusCode.Cancelled)
            {
                lastError = ex;
                if (stopwatch.ElapsedMilliseconds - lastLogElapsed >= 5000)
                {
                    Serilog.Log.Information("Waiting for RPC server to start ({Elapsed} ms, {StatusCode}).", stopwatch.ElapsedMilliseconds, ex.StatusCode);
                    lastLogElapsed = stopwatch.ElapsedMilliseconds;
                }
            }
            await Task.Delay(200, cancellationToken).ConfigureAwait(false);
        }
        throw new TimeoutException($"RPC server did not start within {RpcServerStartupTimeout.TotalSeconds:0} seconds.", lastError);
    }



    private static GrpcChannel CreateChannel()
    {
        var connectionFactory = new NamedPipesConnectionFactory(PipeName);
        var httpClient = new HttpClient(new SocketsHttpHandler
        {
            ConnectCallback = connectionFactory.ConnectAsync,
            // 防止因为系统代理无法建立连接
            UseProxy = false,
        }, true)
        {
            // 不使用 HttpClient 默认的 100 秒超时；gRPC 调用由各自的 deadline / CancellationToken 控制。
            Timeout = Timeout.InfiniteTimeSpan,
        };
        httpClient.DefaultRequestHeaders.Add("Authorization", Authorization);
        return GrpcChannel.ForAddress("http://localhost", new GrpcChannelOptions
        {
            HttpClient = httpClient,
        });
    }




    public static T CreateRpcClient<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] T>() where T : ClientBase<T>
    {
        return (T)Activator.CreateInstance(typeof(T), CreateChannel())!;
    }




}
