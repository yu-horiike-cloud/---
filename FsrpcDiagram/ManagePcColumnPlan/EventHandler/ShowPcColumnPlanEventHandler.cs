using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;

namespace FsrpcDiagram.ManagePcColumnPlan.EventHandler
{
    class ShowPcColumnPlanEventHandler : IExternalEventHandler
    {
        string _fileName;
        public void SetFileName(string fileName)
        {
            _fileName = fileName;
        }

        public void Execute(UIApplication uiapp)
        {
            Document doc = uiapp.ActiveUIDocument.Document;


            if (File.Exists(_fileName))
            {
                uiapp.OpenAndActivateDocument(_fileName);
            }
            else
            {
                Utils.Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_PCCOLUMNPLAN_SHOW_NOTEXIST);
            }

        }

        public string GetName()
        {
            return nameof(ShowPcColumnPlanEventHandler);
        }
    }

}
