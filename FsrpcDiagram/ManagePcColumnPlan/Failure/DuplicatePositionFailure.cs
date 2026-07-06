using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;

namespace FsrpcDiagram.ManagePcColumnPlan.Failure
{
    class DuplicatePositionFailure : IFailuresPreprocessor
	{
		Guid _id = new Guid("{b4176cef-6086-45a8-a066-c3fd424c9412}");
		public FailureProcessingResult PreprocessFailures(FailuresAccessor failuresAccessor)
		{
			IList<FailureMessageAccessor> failureList = failuresAccessor.GetFailureMessages();
			for (int i = failureList.Count - 1; i >= 0; i--)
			{
				FailureMessageAccessor failure = failureList[i];
				if (failure.GetFailureDefinitionId().Guid == _id)
					failuresAccessor.DeleteWarning(failure);
			}
			return FailureProcessingResult.Continue;
		}
	}
}
