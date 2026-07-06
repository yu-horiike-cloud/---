using System.ComponentModel;
using System.Runtime.Serialization;

namespace FsrpcDiagram.UI.ViewModel
{
	[DataContract]
	public class BaseViewModel : INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler PropertyChanged;

		protected void OnPropertyChanged(string propertyName)
		{
			this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
		}
	}
}
