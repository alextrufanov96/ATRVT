using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System.Reflection;

namespace ReinforcementPlugin
{
    public class Application : IExternalApplication
    {
        public Result OnStartup(UIControlledApplication application)
        {
            try
            {
                // Create a ribbon panel
                RibbonPanel panel = application.CreateRibbonPanel("Армирование");

                // Create push button data for PlaceRebarCommand
                PushButtonData placeRebarData = new PushButtonData(
                    "PlaceRebar",
                    "Разместить\nарматуру",
                    Assembly.GetExecutingAssembly().Location,
                    "ReinforcementPlugin.Commands.PlaceRebarCommand");

                // Create push button data for TagRebarCommand
                PushButtonData tagRebarData = new PushButtonData(
                    "TagRebar",
                    "Маркировать\nарматуру",
                    Assembly.GetExecutingAssembly().Location,
                    "ReinforcementPlugin.Commands.TagRebarCommand");

                // Create push button data for ScheduleRebarCommand
                PushButtonData scheduleRebarData = new PushButtonData(
                    "ScheduleRebar",
                    "Спецификация\nарматуры",
                    Assembly.GetExecutingAssembly().Location,
                    "ReinforcementPlugin.Commands.ScheduleRebarCommand");

                // Create push button data for FindRebarDuplicatesCommand
                PushButtonData findDuplicatesData = new PushButtonData(
                    "FindRebarDuplicates",
                    "Дубли\nарматуры",
                    Assembly.GetExecutingAssembly().Location,
                    "ReinforcementPlugin.Commands.FindRebarDuplicatesCommand");

                // Add buttons to panel
                panel.AddItem(placeRebarData);
                panel.AddItem(tagRebarData);
                panel.AddItem(scheduleRebarData);
                panel.AddItem(findDuplicatesData);

                return Result.Succeeded;
            }
            catch
            {
                return Result.Failed;
            }
        }

        public Result OnShutdown(UIControlledApplication application)
        {
            return Result.Succeeded;
        }
    }
}
