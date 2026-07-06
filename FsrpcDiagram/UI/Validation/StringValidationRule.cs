using System.Windows.Controls;


namespace FsrpcDiagram.UI.Validation
{
	public class StringValidationRule : ValidationRule
	{
		public override ValidationResult Validate(object value, System.Globalization.CultureInfo cultureInfo)
		{
			if (string.IsNullOrEmpty(value as string))
				return new ValidationResult(false, Properties.Resources.ERRTOOLTIP_STRINGVAL_REQUIRED);

			return new ValidationResult(true, null);
		}
	}
}
