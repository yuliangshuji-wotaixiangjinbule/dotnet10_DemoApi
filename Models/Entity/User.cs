using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DemoApi.Models.Entity
{
    /// <summary>
    /// 用户表
    /// </summary>
    public class User
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Column("name")]
        public string? Name { get; set; }

        public int Age { get; set; }

        public string? Email { get; set; }

        [Column("Is_Deleted")]
        public bool IsDeleted { get; set; }

        [Column("Create_Time")]
        public DateTime? CreateTime { get; set; }

        [Column("Update_Time")]
        public DateTime? UpdateTime { get; set; }

        public int Gender { get; set; }

    }

}
