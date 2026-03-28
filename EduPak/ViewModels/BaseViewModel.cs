// ViewModels/BaseViewModel.cs
using System.ComponentModel.DataAnnotations;

namespace EduSpark.ViewModels
{
    public class BaseViewModel
    {
        public string SuccessMessage { get; set; }
        public string ErrorMessage { get; set; }
        public string WarningMessage { get; set; }
    }
}