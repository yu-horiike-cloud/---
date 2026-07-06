using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FsrpcDiagram.ManagePcColumnPlan.Failure
{
	class UpdatePcColumnPlanFailure : IFailuresPreprocessor
	{
		public FailureProcessingResult PreprocessFailures(FailuresAccessor failuresAccessor)
		{
			failuresAccessor.DeleteAllWarnings();

			return FailureProcessingResult.Continue;
		}
	}
}
