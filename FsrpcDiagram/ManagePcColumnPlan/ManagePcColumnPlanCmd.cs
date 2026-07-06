using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.ApplicationServices;

namespace FsrpcDiagram.ManagePcColumnPlan
{
	[Transaction(TransactionMode.Manual)]
	class ManagePcColumnPlanCmd : IExternalCommand
	{
		public Result Execute(
			ExternalCommandData commandData,
			ref string message,
			ElementSet elements)
		{
			UIApplication uiapp = commandData.Application;
			UIDocument uidoc = uiapp.ActiveUIDocument;
			Application app = uiapp.Application;
			Document doc = uidoc.Document;

			App.thisApp.ShowManagePcColumnPlanPane(uiapp);


			return Result.Succeeded;
		}
	}
}
