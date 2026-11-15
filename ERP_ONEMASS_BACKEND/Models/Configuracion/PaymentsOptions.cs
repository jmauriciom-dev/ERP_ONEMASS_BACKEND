using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Configuracion
{
    public sealed class PaymentsOptions
    {
        [Range(1, int.MaxValue)]
        public int DefaultAuthorizerUserId { get; set; }

        [Range(1, short.MaxValue)]
        public short DefaultAuthorizationLevel { get; set; }
    }





}
