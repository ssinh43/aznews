using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace aznews.Models
{
    [Table("tblPostChunk")]
    public class tblPostChunk
    {
        [Key]
        public long ChunkID { get; set; }
        public long PostID { get; set; }
        public int ChunkIndex { get; set; }
        public string Content { get; set; } = string.Empty;
        public string PostHash { get; set; } = string.Empty;
        public string EmbeddingModel { get; set; } = string.Empty;
        public byte[] Embedding { get; set; } = Array.Empty<byte>();
    }
}