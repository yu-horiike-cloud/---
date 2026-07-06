using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FsrpcDiagram.Utils
{
	public static class ScheduleUtils
	{
		public static ScheduleField FindField(ViewSchedule schedule, string name)
		{
			ScheduleDefinition definition = schedule.Definition;
			ScheduleField foundField = null;

			foreach (ScheduleFieldId fieldId in definition.GetFieldOrder())
			{
				foundField = definition.GetField(fieldId);

				if (foundField.GetName() == name)
				{
					return foundField;
				}
			}

			return null;
		}

		public static ScheduleField FindField(ViewSchedule schedule, BuiltInParameter paramId)
		{
			ScheduleDefinition definition = schedule.Definition;
			ScheduleField foundField = null;

			foreach (ScheduleFieldId fieldId in definition.GetFieldOrder())
			{
				foundField = definition.GetField(fieldId);

				if (foundField.ParameterId.IntegerValue == (int)paramId)
				{
					return foundField;
				}
			}

			return null;
		}

		public static SchedulableField FindSchedulableField(ViewSchedule schedule, string paramName)
		{
			ScheduleDefinition definition = schedule.Definition;
			return definition.GetSchedulableFields().ToList().Find(x => x.GetName(schedule.Document) == paramName);
		}

		public static SchedulableField FindSchedulableField(ViewSchedule schedule, BuiltInParameter paramId)
		{
			ScheduleDefinition definition = schedule.Definition;
			return definition.GetSchedulableFields().ToList().Find(x => x.ParameterId.IntegerValue == (int)paramId);
		}
	}
}
