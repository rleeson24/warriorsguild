using System.Threading.Tasks;
using WarriorsGuild.Storage.Models;
using System.Threading;

namespace WarriorsGuild.Storage
{
    public interface IFileProvider
    {
        Task<FileDownloadResult> DownloadFile( WarriorsGuildFileType fileType, string id, CancellationToken cancellationToken );
        Task<FileUploadResult> UploadFileAsync( WarriorsGuildFileType fileType, string srcFileName, string id, string mediaType, CancellationToken cancellationToken );
    }
}