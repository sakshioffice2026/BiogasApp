using System.Text.RegularExpressions;
using BiogasApp.Database.Enums;
using BiogasApp.Model.DTOs;
using BiogasApp.Repositories.Contracts;

namespace BiogasApp.Repositories.Repositories;

/// <summary>
/// Reads legacy Biogas equipment (Guid ids) from the latest P&ID of a project, using the
/// existing datasheet generator. Read-only: nothing is written here.
/// SourceEquipmentId is the P&ID equipment node id.
/// </summary>
public class BiogasDatasheetSourceAdapter : IDatasheetSourceAdapter
{
    private readonly IPidRepository _pid;
    private readonly IDatasheetExport _datasheets;

    public BiogasDatasheetSourceAdapter(IPidRepository pid, IDatasheetExport datasheets)
    {
        _pid = pid;
        _datasheets = datasheets;
    }

    public DatasheetSourceSystem SourceSystem => DatasheetSourceSystem.Biogas;

    public async Task<CommonDatasheetWorkspaceDto?> GetWorkspaceAsync(
        string projectId,
        CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(projectId, out var id) || id == Guid.Empty)
        {
            return null;
        }

        var projectName = await _pid.GetProjectNameAsync(id, cancellationToken);
        if (projectName is null)
        {
            return null;
        }

        var workspace = new CommonDatasheetWorkspaceDto
        {
            SourceSystem = DatasheetSourceSystem.Biogas,
            SourceProjectId = id.ToString(),
            ProjectName = projectName,
            PlantType = "Biogas"
        };

        var set = await LoadLatestSetAsync(id, cancellationToken);
        if (set is null)
        {
            return workspace;
        }

        foreach (var item in set.Items)
        {
            workspace.Items.Add(new CommonDatasheetListItemDto
            {
                SourceEquipmentId = item.NodeId.ToString(),
                Tag = item.Tag,
                Name = item.Name,
                EquipmentType = item.EquipmentType,
                Quantity = item.Quantity
            });
        }

        return workspace;
    }

    public async Task<CommonDatasheetDto?> GetGeneratedAsync(
        string projectId,
        string equipmentId,
        CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(projectId, out var id) || id == Guid.Empty
            || !Guid.TryParse(equipmentId, out var nodeId))
        {
            return null;
        }

        var set = await LoadLatestSetAsync(id, cancellationToken);
        var item = set?.Items.FirstOrDefault(i => i.NodeId == nodeId);
        if (set is null || item is null)
        {
            return null;
        }

        var dto = new CommonDatasheetDto
        {
            SourceSystem = DatasheetSourceSystem.Biogas,
            SourceProjectId = id.ToString(),
            SourceEquipmentId = nodeId.ToString(),
            ProjectName = set.ProjectName,
            Tag = item.Tag,
            Name = item.Name,
            EquipmentType = item.EquipmentType,
            Quantity = item.Quantity
        };

        AddFields(dto, DatasheetFieldGroup.Process, item.Process);
        AddFields(dto, DatasheetFieldGroup.Mechanical, item.Mechanical);
        AddFields(dto, DatasheetFieldGroup.Utilities, item.Utilities);
        AddFields(dto, DatasheetFieldGroup.Notes, item.Notes);

        dto.Vendor = new CommonDatasheetVendorDto
        {
            Make = item.Vendor.Make,
            Model = item.Vendor.Model,
            Material = item.Vendor.Material,
            WeightKg = item.Vendor.WeightKg,
            Price = item.Vendor.Price,
            Currency = item.Vendor.Currency,
            DeliveryWeeks = item.Vendor.DeliveryWeeks,
            Remarks = item.Vendor.Remarks
        };

        return dto;
    }

    private async Task<EquipmentDatasheetSetDto?> LoadLatestSetAsync(Guid projectId, CancellationToken cancellationToken)
    {
        // Newest P&ID first. Projects without a P&ID have no datasheet items yet.
        var diagrams = await _pid.GetByProjectAsync(projectId, cancellationToken);
        var latest = diagrams.FirstOrDefault();
        return latest is null
            ? null
            : await _datasheets.GetDatasheetsAsync(latest.Id, cancellationToken);
    }

    private static void AddFields(CommonDatasheetDto dto, DatasheetFieldGroup group, List<DatasheetFieldDto> source)
    {
        var order = 0;
        foreach (var f in source)
        {
            dto.Fields.Add(new CommonDatasheetFieldDto
            {
                Group = group,
                Key = ToKey(f.Label),
                Label = f.Label,
                Value = f.Value,
                Unit = f.Unit,
                SortOrder = order++,
                Source = DatasheetValueSource.Calculated
            });
        }
    }

    private static string ToKey(string label)
    {
        var key = Regex.Replace(label.Trim().ToLowerInvariant(), "[^a-z0-9]+", "_").Trim('_');
        return key.Length == 0 ? "field" : key;
    }
}