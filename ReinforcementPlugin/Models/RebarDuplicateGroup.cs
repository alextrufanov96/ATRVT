using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ReinforcementPlugin.Models
{
    /// <summary>
    /// Представляет группу дубликатов арматурных стержней
    /// </summary>
    public class RebarDuplicateGroup
    {
        public int Id { get; set; }
        public List<ElementId> RebarElementIds { get; set; } = new List<ElementId>();
        public XYZ Location { get; set; } = XYZ.Zero;
        public string RebarType { get; set; } = string.Empty;
        public double Length { get; set; }
        public double Diameter { get; set; }
        
        // Для отображения в UI
        public bool IsSelected { get; set; } = true;
        public string DisplayName => $"Группа {Id}: {RebarElementIds.Count} стержней";
        
        public RebarDuplicateGroup()
        {
        }
        
        public RebarDuplicateGroup(int id, List<ElementId> elementIds, XYZ location)
        {
            Id = id;
            RebarElementIds = elementIds;
            Location = location;
        }
    }
    
    /// <summary>
    /// Модель для отображения параметров арматуры (LookUp стиль)
    /// </summary>
    public class RebarParameterInfo
    {
        public string ParameterName { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
        public string UnitType { get; set; } = string.Empty;
    }
}
