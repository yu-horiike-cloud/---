using Autodesk.Revit.DB;
using System.Collections.Generic;

namespace FsrpcDiagram.ConvertModel.Failure
{
	class JoinGeometryFailure : IFailuresPreprocessor
	{
		public FailureProcessingResult PreprocessFailures(FailuresAccessor failuresAccessor)
		{
			IList<FailureMessageAccessor> failureList = failuresAccessor.GetFailureMessages();
			for (int i = failureList.Count - 1; i >= 0; i--)
			{
				FailureMessageAccessor failure = failureList[i];

				FailureDefinitionId id = failure.GetFailureDefinitionId();
				
				{
					//failuresAccessor.DeleteWarning(failure);
				}
			}
			return FailureProcessingResult.Continue;			
		}		
	}
}
