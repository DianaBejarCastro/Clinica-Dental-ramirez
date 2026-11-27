using ClinicaRamirez.Api.Application.Identity;
using Minio;
using Minio.DataModel.Args;
using Minio.Exceptions;
namespace ClinicaRamirez.Api.Application.ClinicalCare;
public interface IRadiographStorage
{
    bool Available { get; }
    Task Put(string key, byte[] bytes, string mimeType, CancellationToken ct);
    Task<byte[]> Read(string key, long expectedSize, CancellationToken ct);
    Task Delete(string key, CancellationToken ct);
}
// Dedicated private bucket: no URLs, public origin, bucket creation or credential logging.
public sealed class MinioRadiographStorage(IConfiguration config) : IRadiographStorage
{
    private string? Value(string key) => config["RadiographStorage:" + key];
    public bool Available => new[] { "Endpoint", "AccessKey", "SecretKey", "Bucket" }.All(k => !string.IsNullOrWhiteSpace(Value(k)));
    private IMinioClient Client()
    {
        if (!Available) throw new ApiException(503, "El almacenamiento privado de radiografías no está configurado.");
        return new MinioClient().WithEndpoint(Value("Endpoint")).WithCredentials(Value("AccessKey"), Value("SecretKey")).WithSSL().Build();
    }
    private async Task<IMinioClient> PrivateClient(CancellationToken ct)
    {
        var client = Client();
        try {
            string? policy;
            try { policy = await client.GetPolicyAsync(new GetPolicyArgs().WithBucket(Value("Bucket")), ct); }
            catch (MinioException error) when (error.Response?.Code == "NoSuchBucketPolicy") { policy = null; }
            if (!string.IsNullOrWhiteSpace(policy)) throw new ApiException(503, "El bucket de radiografías debe ser privado y no tener política pública.");
            return client;
        }
        catch { client.Dispose(); throw; }
    }
    public async Task Put(string key, byte[] bytes, string mimeType, CancellationToken ct)
    {
        using var client = await PrivateClient(ct); using var stream = new MemoryStream(bytes, false);
        await client.PutObjectAsync(new PutObjectArgs().WithBucket(Value("Bucket")).WithObject(key).WithStreamData(stream).WithObjectSize(bytes.Length).WithContentType(mimeType), ct);
    }
    public async Task<byte[]> Read(string key, long expectedSize, CancellationToken ct)
    {
        if (expectedSize is <= 0 or > RadiographImages.MaxFileBytes) throw new ApiException(409, "Archivo no disponible.");
        using var client = await PrivateClient(ct); using var output = new MemoryStream();
        await client.GetObjectAsync(new GetObjectArgs().WithBucket(Value("Bucket")).WithObject(key).WithCallbackStream(async (stream, token) => {
            var buffer = new byte[81920]; int count;
            while ((count = await stream.ReadAsync(buffer, token)) > 0) {
                if (output.Length + count > expectedSize) throw new ApiException(409, "Archivo no disponible.");
                await output.WriteAsync(buffer.AsMemory(0, count), token);
            }
        }), ct);
        if (output.Length != expectedSize) throw new ApiException(409, "Archivo no disponible.");
        return output.ToArray();
    }
    public async Task Delete(string key, CancellationToken ct)
    {
        using var client = await PrivateClient(ct);
        await client.RemoveObjectAsync(new RemoveObjectArgs().WithBucket(Value("Bucket")).WithObject(key), ct);
    }
}
