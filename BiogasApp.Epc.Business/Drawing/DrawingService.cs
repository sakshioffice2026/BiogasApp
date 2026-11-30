using BiogasApp.Epc.Business.Contracts;
using BiogasApp.Epc.Database.Entities;
using BiogasApp.Epc.Database.Enums;
using BiogasApp.Epc.Model.DTOs;
using BiogasApp.Epc.Repositories.Contracts;
using IArtifactStorage = BiogasApp.Repositories.Contracts.IArtifactStorage;

namespace BiogasApp.Epc.Business.Drawing;

public class DrawingService : IDrawingService
{
    private readonly IDrawingRepository _drawings;
    private readonly IProposalService _proposals;
    private readonly IProjectService _projects;
    private readonly IArtifactStorage _storage;

    public DrawingService(
        IDrawingRepository drawings,
        IProposalService proposals,
        IProjectService projects,
        IArtifactStorage storage)
    {
        _drawings = drawings;
        _proposals = proposals;
        _projects = projects;
        _storage = storage;
    }

    public async Task<IReadOnlyList<DrawingDto>> GetByProjectAsync(
    long projectId,
    DrawingType? type = null,
    CancellationToken cancellationToken = default)
    {
        var records = await _drawings.GetByProjectAsync(projectId, type, cancellationToken);
        return records.Select(ToDto).ToList();
    }

    public async Task<DrawingDto> GeneratePfdAsync(
    long projectId,
    string? generatedBy = null,
    CancellationToken cancellationToken = default)
    {
        var project = await _projects.GetByIdAsync(projectId, cancellationToken)
            ?? throw new InvalidOperationException($"Project {projectId} was not found.");

        var calculations = await _proposals.GetByProjectAsync(projectId, cancellationToken);
        var latest = calculations
            .OrderByDescending(x => x.VersionNo)
            .ThenByDescending(x => x.Id)
            .FirstOrDefault()
            ?? throw new InvalidOperationException("The project has no calculation yet. Calculate it before generating a PFD.");

        var proposal = await _proposals.GetByIdAsync(latest.Id, cancellationToken)
            ?? throw new InvalidOperationException("The project calculation was not found.");

        if (proposal.Equipment.Count == 0)
        {
            throw new InvalidOperationException("The project has no calculated equipment. Calculate it before generating a PFD.");
        }

        var revision = await _drawings.GetNextRevisionNoAsync(projectId, DrawingType.Pfd, cancellationToken);

        var model = EpcPfdBuilder.Build(proposal, project);
        model.RevisionNo = revision;

        var bytes = EpcPfdDxfWriter.Write(model, DateTime.UtcNow);

        var fileName = $"{SafeName(project.ProjectCode)}-PFD-R{revision}.dxf";
        string filePath;
        using (var stream = new MemoryStream(bytes))
        {
            filePath = await _storage.SaveAsync(ProjectFolderId(projectId), fileName, stream, cancellationToken);
        }

        var record = new DrawingRecord
        {
            ProjectId = projectId,
            DrawingType = DrawingType.Pfd,
            DrawingNo = model.DrawingNo,
            Title = model.Title,
            RevisionNo = revision,
            Status = 1,
            FileName = fileName,
            FilePath = filePath,
            GeneratedBy = generatedBy
        };

        await _drawings.AddAsync(record, cancellationToken);
        await _drawings.SaveChangesAsync(cancellationToken);
        await _drawings.SupersedePreviousAsync(projectId, DrawingType.Pfd, record.Id, cancellationToken);

        return ToDto(record);
    }

    public async Task<DrawingFileDto?> GetFileAsync(
        long drawingId,
        CancellationToken cancellationToken = default)
    {
        var record = await _drawings.GetByIdAsync(drawingId, cancellationToken);
        if (record is null) return null;

        await using var stream = await _storage.OpenReadAsync(record.FilePath, cancellationToken);
        if (stream is null) return null;

        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, cancellationToken);

        return new DrawingFileDto
        {
            FileName = record.FileName,
            ContentType = ContentTypeOf(record.FileName),
            Content = buffer.ToArray()
        };
    }

    private static Guid ProjectFolderId(long projectId)
    {
        var bytes = new byte[16];
        BitConverter.GetBytes(projectId).CopyTo(bytes, 0);
        "EPCDRAW"u8.CopyTo(bytes.AsSpan(8));
        return new Guid(bytes);
    }

    private static string SafeName(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(value.Select(c => invalid.Contains(c) ? '_' : c).ToArray());
        return string.IsNullOrWhiteSpace(cleaned) ? "EPC" : cleaned;
    }

    private static string ContentTypeOf(string fileName) =>
        Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".dxf" => "application/dxf",
            ".svg" => "image/svg+xml",
            ".pdf" => "application/pdf",
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            _ => "application/octet-stream"
        };

    private static DrawingDto ToDto(DrawingRecord record) => new()
    {
        Id = record.Id,
        ProjectId = record.ProjectId,
        DrawingType = (int)record.DrawingType,
        DrawingTypeName = record.DrawingType.ToString(),
        DrawingNo = record.DrawingNo,
        Title = record.Title,
        RevisionNo = record.RevisionNo,
        Status = record.Status,
        StatusName = record.Status switch
        {
            1 => "Draft",
            2 => "In Review",
            3 => "Approved",
            4 => "Rejected",
            5 => "Superseded",
            _ => "Unknown"
        },
        FileName = record.FileName,
        GeneratedBy = record.GeneratedBy,
        CreatedAt = record.CreatedAt
    };
}
