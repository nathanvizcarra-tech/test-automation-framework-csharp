using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using TestAutomation.Core.Helpers;

namespace TestAutomation.Core.Aws;

/// <summary>
/// Uploads and deletes report files in the bucket named by <c>AWS_S3_BUCKET</c>. Credentials and region come from
/// the usual AWS sources (environment variables, profile, role).
/// </summary>
public sealed class S3Service : IDisposable
{
    private static readonly LogHelper Logger = LogHelper.For<S3Service>();

    private readonly AmazonS3Client _client = new();

    public void UploadFile(string folder, string path)
    {
        string key = $"{folder}/{Path.GetFileName(path)}";
        var request = new PutObjectRequest { BucketName = Constants.BucketName, Key = key, FilePath = path };
        request.Metadata.Add("title", "automation-report");
        try
        {
            _client.PutObjectAsync(request).GetAwaiter().GetResult();
            Logger.Info("Uploaded {Path:l} to s3://{Bucket:l}/{Key:l}", path, Constants.BucketName, key);
        }
        catch (Exception e) when (e is AmazonServiceException or AmazonClientException)
        {
            Logger.Fail($"Failed to upload {path} to S3: {e.Message}");
        }
    }

    public void DeleteFile(string folder, string fileName)
    {
        string key = $"{folder}/{fileName}";
        try
        {
            _client.DeleteObjectAsync(Constants.BucketName, key).GetAwaiter().GetResult();
        }
        catch (Exception e) when (e is AmazonServiceException or AmazonClientException)
        {
            Logger.Fail($"Failed to delete s3://{Constants.BucketName}/{key}: {e.Message}");
        }
    }

    public void Dispose() => _client.Dispose();
}
