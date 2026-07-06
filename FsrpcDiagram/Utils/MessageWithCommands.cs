using System;
using WINDLG = Microsoft.WindowsAPICodePack.Dialogs;

namespace FsrpcDiagram.Utils
{
	class MessageWithCommands
	{
		WINDLG.TaskDialog _dialog;
		public WINDLG.TaskDialogResult ButtonResult = WINDLG.TaskDialogResult.None;
		public int Result = -1;


		public MessageWithCommands(
			string title,
			string msg,
			string maincontent,
			WINDLG.TaskDialogStandardIcon icon,
			WINDLG.TaskDialogStandardButtons buttons,
			string[] commands,
			IntPtr parent
			)
		{
			_dialog = new WINDLG.TaskDialog()
			{
				Caption = title,
				Text = msg,
				InstructionText = maincontent,
				Icon = icon,
				StandardButtons = buttons,
				OwnerWindowHandle = parent,
			};

			for (int i = 0; i < commands.Length; i++)
			{
				WINDLG.TaskDialogCommandLink link = new WINDLG.TaskDialogCommandLink(i.ToString(), commands[i]);
				link.Enabled = true;
				link.Click += new EventHandler(ClickCommand);
				_dialog.Controls.Add(link);
			}

			ButtonResult = _dialog.Show();
		}

		void ClickCommand(object sender, EventArgs e)
		{
			_dialog.Close();

			WINDLG.TaskDialogCommandLink link = sender as WINDLG.TaskDialogCommandLink;

			Result = int.Parse(link.Name);
		}
	}
}
