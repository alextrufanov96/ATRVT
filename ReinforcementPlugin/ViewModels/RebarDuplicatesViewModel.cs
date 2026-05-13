using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using ReinforcementPlugin.Models;

namespace ReinforcementPlugin.ViewModels
{
    public class RebarDuplicatesViewModel : INotifyPropertyChanged
    {
        private ObservableCollection<RebarDuplicateGroup> _duplicateGroups = new();
        private RebarDuplicateGroup? _selectedGroup;
        private ObservableCollection<RebarParameterInfo> _parameters = new();
        private string _statusMessage = "Готов к поиску дубликатов";
        private bool _isSearching;
        private double _toleranceMm = 10.0;

        public UIDocument UiDocument { get; set; }
        public Document Document { get; set; }

        public ObservableCollection<RebarDuplicateGroup> DuplicateGroups
        {
            get => _duplicateGroups;
            set { _duplicateGroups = value; OnPropertyChanged(); }
        }

        public RebarDuplicateGroup? SelectedGroup
        {
            get => _selectedGroup;
            set
            {
                _selectedGroup = value;
                OnPropertyChanged();
                LoadParameters();
            }
        }

        public ObservableCollection<RebarParameterInfo> Parameters
        {
            get => _parameters;
            set { _parameters = value; OnPropertyChanged(); }
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set { _statusMessage = value; OnPropertyChanged(); }
        }

        public bool IsSearching
        {
            get => _isSearching;
            set { _isSearching = value; OnPropertyChanged(); }
        }

        public double ToleranceMm
        {
            get => _toleranceMm;
            set
            {
                _toleranceMm = value;
                OnPropertyChanged();
            }
        }

        // Commands
        public ICommand FindDuplicatesCommand { get; }
        public ICommand SelectInModelCommand { get; }
        public ICommand IsolateInModelCommand { get; }
        public ICommand DeleteDuplicatesCommand { get; }
        public ICommand RefreshParametersCommand { get; }
        public ICommand SelectAllCommand { get; }
        public ICommand DeselectAllCommand { get; }

        public RebarDuplicatesViewModel(UIDocument uiDoc, Document doc)
        {
            UiDocument = uiDoc;
            Document = doc;

            FindDuplicatesCommand = new RelayCommand(FindDuplicates);
            SelectInModelCommand = new RelayCommand(SelectInModel, CanExecuteWithSelectedGroup);
            IsolateInModelCommand = new RelayCommand(IsolateInModel, CanExecuteWithSelectedGroup);
            DeleteDuplicatesCommand = new RelayCommand(DeleteDuplicates, CanExecuteWithSelectedGroup);
            RefreshParametersCommand = new RelayCommand(LoadParameters, CanExecuteWithSelectedGroup);
            SelectAllCommand = new RelayCommand(SelectAll);
            DeselectAllCommand = new RelayCommand(DeselectAll);
        }

        private bool CanExecuteWithSelectedGroup(object? parameter)
        {
            return SelectedGroup != null && SelectedGroup.RebarElementIds.Count > 0;
        }

        private void FindDuplicates()
        {
            try
            {
                IsSearching = true;
                StatusMessage = "Поиск дубликатов...";

                var toleranceFeet = ToleranceMm / 304.8; // Convert mm to feet

                // Collect all rebar elements
                var collector = new FilteredElementCollector(Document);
                var rebars = collector.OfCategory(BuiltInCategory.OST_Rebar)
                    .WhereElementIsNotElementType()
                    .ToElements();

                if (rebars.Count == 0)
                {
                    StatusMessage = "Арматурные стержни не найдены";
                    IsSearching = false;
                    return;
                }

                // Group rebars by location with tolerance
                var groups = new Dictionary<string, List<Element>>();
                
                foreach (var rebar in rebars)
                {
                    var location = GetRebarLocation(rebar);
                    if (location == null) continue;

                    // Create a key based on rounded coordinates
                    var key = CreateLocationKey(location, toleranceFeet);
                    
                    if (!groups.ContainsKey(key))
                    {
                        groups[key] = new List<Element>();
                    }
                    groups[key].Add(rebar);
                }

                // Filter groups with duplicates (more than 1 rebar)
                DuplicateGroups.Clear();
                int groupId = 1;
                
                foreach (var kvp in groups)
                {
                    if (kvp.Value.Count > 1)
                    {
                        var elementIds = kvp.Value.Select(e => e.Id).ToList();
                        var firstRebar = kvp.Value.First() as Rebar;
                        var location = GetRebarLocation(firstRebar) ?? XYZ.Zero;

                        var group = new RebarDuplicateGroup(groupId, elementIds, location)
                        {
                            RebarType = firstRebar?.Name ?? "Неизвестно",
                            Length = GetRebarLength(firstRebar),
                            Diameter = GetRebarDiameter(firstRebar)
                        };

                        DuplicateGroups.Add(group);
                        groupId++;
                    }
                }

                if (DuplicateGroups.Count > 0)
                {
                    StatusMessage = $"Найдено {DuplicateGroups.Count} групп дубликатов";
                }
                else
                {
                    StatusMessage = "Дубликаты не найдены";
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Ошибка: {ex.Message}";
            }
            finally
            {
                IsSearching = false;
            }
        }

        private XYZ? GetRebarLocation(Element? rebar)
        {
            if (rebar == null) return null;

            // Try to get location point
            var location = rebar.Location;
            if (location is LocationPoint locationPoint)
            {
                return locationPoint.Point;
            }

            // For curve-based rebars, get the start point of the first curve
            if (location is LocationCurve locationCurve)
            {
                var curve = locationCurve.Curve;
                if (curve != null)
                {
                    return curve.GetEndPoint(0);
                }
            }

            return null;
        }

        private string CreateLocationKey(XYZ location, double tolerance)
        {
            // Round coordinates to tolerance
            var x = Math.Round(location.X / tolerance) * tolerance;
            var y = Math.Round(location.Y / tolerance) * tolerance;
            var z = Math.Round(location.Z / tolerance) * tolerance;

            return $"{x:F6},{y:F6},{z:F6}";
        }

        private double GetRebarLength(Rebar? rebar)
        {
            if (rebar == null) return 0;
            
            try
            {
                var lengthParam = rebar.get_Parameter(BuiltInParameter.REBAR_ELEMENT_LENGTH);
                if (lengthParam != null)
                {
                    return lengthParam.AsDouble();
                }
            }
            catch { }

            return 0;
        }

        private double GetRebarDiameter(Rebar? rebar)
        {
            if (rebar == null) return 0;

            try
            {
                var diameterParam = rebar.get_Parameter(BuiltInParameter.REBAR_BAR_DIAMETER);
                if (diameterParam != null)
                {
                    return diameterParam.AsDouble();
                }
            }
            catch { }

            return 0;
        }

        private void SelectInModel()
        {
            if (SelectedGroup == null) return;

            try
            {
                UiDocument.Selection.SetElementIds(SelectedGroup.RebarElementIds);
                StatusMessage = $"Выбрано {SelectedGroup.RebarElementIds.Count} элементов";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Ошибка выделения: {ex.Message}";
            }
        }

        private void IsolateInModel()
        {
            if (SelectedGroup == null) return;

            try
            {
                using (var transaction = new Transaction(Document, "Изолировать арматуру"))
                {
                    transaction.Start();
                    
                    var tempViewId = UiDocument.ActiveView.Id;
                    var view = Document.GetElement(tempViewId) as View;
                    
                    if (view != null)
                    {
                        var elementIds = new List<ElementId>(SelectedGroup.RebarElementIds);
                        view.IsolateElementsTemporary(elementIds);
                    }
                    
                    transaction.Commit();
                }
                
                StatusMessage = "Элементы изолированы во временном режиме";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Ошибка изоляции: {ex.Message}";
            }
        }

        private void DeleteDuplicates()
        {
            if (SelectedGroup == null) return;

            try
            {
                var result = System.Windows.MessageBox.Show(
                    $"Вы уверены, что хотите удалить {SelectedGroup.RebarElementIds.Count} элементов?",
                    "Подтверждение удаления",
                    System.Windows.MessageBoxButton.YesNo,
                    System.Windows.MessageBoxImage.Warning);

                if (result != System.Windows.MessageBoxResult.Yes)
                {
                    return;
                }

                using (var transaction = new Transaction(Document, "Удалить дубликаты арматуры"))
                {
                    transaction.Start();
                    
                    foreach (var elementId in SelectedGroup.RebarElementIds)
                    {
                        Document.Delete(elementId);
                    }
                    
                    transaction.Commit();
                }

                // Remove from list
                DuplicateGroups.Remove(SelectedGroup);
                SelectedGroup = null;
                
                StatusMessage = "Дубликаты удалены";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Ошибка удаления: {ex.Message}";
            }
        }

        private void LoadParameters()
        {
            if (SelectedGroup == null || SelectedGroup.RebarElementIds.Count == 0)
            {
                Parameters.Clear();
                return;
            }

            try
            {
                var firstRebarId = SelectedGroup.RebarElementIds.First();
                var rebar = Document.GetElement(firstRebarId) as Rebar;
                
                if (rebar == null) return;

                Parameters.Clear();

                // Collect all parameters
                foreach (Parameter param in rebar.Parameters)
                {
                    var paramName = param.Definition.Name;
                    var value = GetParameterValueAsString(param);
                    var unitType = param.Definition.UnitType.ToString();

                    Parameters.Add(new RebarParameterInfo
                    {
                        ParameterName = paramName,
                        Value = value,
                        UnitType = unitType
                    });
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Ошибка загрузки параметров: {ex.Message}";
            }
        }

        private string GetParameterValueAsString(Parameter param)
        {
            try
            {
                switch (param.StorageType)
                {
                    case StorageType.Double:
                        var unitTypeId = param.GetUnitTypeId();
                        return param.AsValueString(unitTypeId) ?? param.AsDouble().ToString("F3");
                    case StorageType.Integer:
                        return param.AsInteger().ToString();
                    case StorageType.String:
                        return param.AsString() ?? string.Empty;
                    case StorageType.ElementId:
                        var elemId = param.AsElementId();
                        if (elemId.IntegerValue < 0)
                            return elemId.IntegerValue.ToString();
                        
                        var elem = Document.GetElement(elemId);
                        return elem?.Name ?? elemId.IntegerValue.ToString();
                    default:
                        return string.Empty;
                }
            }
            catch
            {
                return string.Empty;
            }
        }

        private void SelectAll()
        {
            foreach (var group in DuplicateGroups)
            {
                group.IsSelected = true;
            }
            OnPropertyChanged(nameof(DuplicateGroups));
        }

        private void DeselectAll()
        {
            foreach (var group in DuplicateGroups)
            {
                group.IsSelected = false;
            }
            OnPropertyChanged(nameof(DuplicateGroups));
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    /// <summary>
    /// Простая реализация RelayCommand для WPF
    /// </summary>
    public class RelayCommand : ICommand
    {
        private readonly Action<object?> _execute;
        private readonly Func<object?, bool>? _canExecute;

        public RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public RelayCommand(Action execute, Func<bool>? canExecute = null)
            : this(_ => execute(), canExecute != null ? _ => canExecute() : null)
        {
        }

        public event EventHandler? CanExecuteChanged
        {
            add => CommandManager.RequerySuggested += value;
            remove => CommandManager.RequerySuggested -= value;
        }

        public bool CanExecute(object? parameter)
        {
            return _canExecute == null || _canExecute(parameter);
        }

        public void Execute(object? parameter)
        {
            _execute(parameter);
        }
    }
}
