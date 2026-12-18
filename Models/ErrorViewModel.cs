namespace TimeCapsule.Models
{
    /// <summary>
    /// Datos de la vista de error, incluido el identificador de solicitud opcional.
    /// </summary>
    public class ErrorViewModel
    {
        public string? RequestId { get; set; }

        public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
    }
}
