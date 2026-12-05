using System.Globalization;
using System.Text.RegularExpressions;
using BiogasApp.Database.Enums;
using BiogasApp.Epc.Business.Contracts;
using BiogasApp.Epc.Model.DTOs;
using BiogasApp.Model.DTOs;
using BiogasApp.Repositories.Contracts;

namespace BiogasApp.Epc.Business.Services;

/// <summary>
/// Reads EPC equipment (long ids) from the latest proposal of a project and turns it
/// into the common datasheet shape. Read-only: nothing is written here.
/// SourceEquipmentId is the EPC equipment item id.
/// Values are preliminary estimates from the proposal calculation, not validated designs.
/// </summary>
public sealed class EpcDatasheetSourceAdapter : IDatasheetSourceAdapter
{
    private readonly IProjectService _projects;
    private readonly IProposalService _proposals;

    public EpcDatasheetSourceAdapter(IProjectService projects, IProposalService proposals)
    {
        _projects = projects;
        _proposals = proposals;
    }

    public DatasheetSourceSystem SourceSystem => DatasheetSourceSystem.Epc;

    public async Task<CommonDatasheetWorkspaceDto?> GetWorkspaceAsync(
        string projectId,
        CancellationToken cancellationToken = default)
    {
        if (!TryParseId(projectId, out var id))
        {
            return null;
        }

        var project = await _projects.GetByIdAsync(id, cancellationToken);
        if (project is null)
        {
            return null;
        }

        var workspace = new CommonDatasheetWorkspaceDto
        {
            SourceSystem = DatasheetSourceSystem.Epc,
            SourceProjectId = id.ToString(CultureInfo.InvariantCulture),
            ProjectName = project.Name,
            PlantType = ToPlantLabel(project.PlantType)
        };

        var proposal = await LoadLatestProposalAsync(id, cancellationToken);
        if (proposal is null)
        {
            return workspace;
        }

        foreach (var e in proposal.Equipment)
        {
            workspace.Items.Add(new CommonDatasheetListItemDto
            {
                SourceEquipmentId = e.Id.ToString(CultureInfo.InvariantCulture),
                Tag = e.TagNo,
                Name = e.Description,
                EquipmentType = e.UnitTypeName,
                Quantity = 1
            });
        }

        return workspace;
    }

    public async Task<CommonDatasheetDto?> GetGeneratedAsync(
        string projectId,
        string equipmentId,
        CancellationToken cancellationToken = default)
    {
        if (!TryParseId(projectId, out var id) || !TryParseId(equipmentId, out var equipId))
        {
            return null;
        }

        var project = await _projects.GetByIdAsync(id, cancellationToken);
        var proposal = project is null ? null : await LoadLatestProposalAsync(id, cancellationToken);
        var equipment = proposal?.Equipment.FirstOrDefault(e => e.Id == equipId);
        if (project is null || proposal is null || equipment is null)
        {
            return null;
        }

        var basis = $"Proposal {proposal.ProposalNo} v{proposal.VersionNo}";

        var dto = new CommonDatasheetDto
        {
            SourceSystem = DatasheetSourceSystem.Epc,
            SourceProjectId = id.ToString(CultureInfo.InvariantCulture),
            SourceEquipmentId = equipId.ToString(CultureInfo.InvariantCulture),
            ProjectName = project.Name,
            Tag = equipment.TagNo,
            Name = equipment.Description,
            EquipmentType = equipment.UnitTypeName,
            Quantity = 1
        };

        var order = 0;
        foreach (var p in equipment.Parameters.OrderBy(p => p.Key, StringComparer.OrdinalIgnoreCase))
        {
            dto.Fields.Add(new CommonDatasheetFieldDto
            {
                Group = DatasheetFieldGroup.Process,
                Key = ToKey(p.Key),
                Label = ToLabel(p.Key),
                Value = p.Value.ToString("0.###", CultureInfo.InvariantCulture),
                Unit = null,
                SortOrder = order++,
                Source = DatasheetValueSource.Calculated,
                BasisRef = basis
            });
        }

        AddField(dto, DatasheetFieldGroup.Mechanical, "unit_type", "Unit type", equipment.UnitTypeName, 0, basis);
        AddField(dto, DatasheetFieldGroup.Mechanical, "material", "Material of construction", equipment.MaterialName, 1, basis);
        AddField(dto, DatasheetFieldGroup.Notes, "design_status", "Design status",
            "Preliminary estimate from proposal calculation; not a validated design", 0, basis);

        return dto;
    }

    private async Task<ProposalDto?> LoadLatestProposalAsync(long projectId, CancellationToken cancellationToken)
    {
        var proposals = await _proposals.GetByProjectAsync(projectId, cancellationToken);
        var latest = proposals
            .OrderByDescending(x => x.VersionNo)
            .ThenByDescending(x => x.Id)
            .FirstOrDefault();

        var proposal = latest is null
            ? null
            : await _proposals.GetByIdAsync(latest.Id, cancellationToken);

        if (proposal is null || proposal.Equipment.Count == 0)
        {
            try
            {
                proposal = await _proposals.CalculateAsync(projectId, cancellationToken);
            }
            catch (InvalidOperationException)
            {
                return null;
            }
        }

        return proposal;
    }
    

    private static void AddField(
        CommonDatasheetDto dto,
        DatasheetFieldGroup group,
        string key,
        string label,
        string value,
        int sortOrder,
        string basis)
    {
        dto.Fields.Add(new CommonDatasheetFieldDto
        {
            Group = group,
            Key = key,
            Label = label,
            Value = value,
            SortOrder = sortOrder,
            Source = DatasheetValueSource.Calculated,
            BasisRef = basis
        });
    }

    private static bool TryParseId(string value, out long id)
        => long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out id) && id > 0;

    // EPC stores plant type as an int: 1 = ETP, 2 = STP, 3 = ZLD.
    private static string ToPlantLabel(int plantType) => plantType switch
    {
        1 => "ETP",
        2 => "STP",
        3 => "ZLD",
        _ => "EPC"
    };

    private static string ToKey(string name)
    {
        var key = Regex.Replace(name.Trim().ToLowerInvariant(), "[^a-z0-9]+", "_").Trim('_');
        return key.Length == 0 ? "field" : key;
    }

    private static string ToLabel(string name)
    {
        var spaced = Regex.Replace(name.Trim(), "(?<=[a-z0-9])(?=[A-Z])|_+", " ").Trim();
        return spaced.Length == 0
            ? name
            : char.ToUpperInvariant(spaced[0]) + spaced.Substring(1);
    }
}