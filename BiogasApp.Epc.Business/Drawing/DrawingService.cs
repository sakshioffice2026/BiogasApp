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

    public async Task<IReadOnlyList<DrawingDto>> GetByProposalAsync(
        long proposalId,
        DrawingType? type = null,
        CancellationToken cancellationToken = default)
    {
        var records = await _drawings.GetByProposalAsync(proposalId, type, cancellationToken);
        return records.Select(ToDto).ToList();
    }

    public async Task<DrawingDto> GeneratePfdAsync(
        long proposalId,
        string? generatedBy = null,
        CancellationToken cancellationToken = default)
    {
        var proposal = await _proposals.GetByIdAsync(proposalId, cancellationToken)
            ?? throw new InvalidOperationException($"Proposal {proposalId} was not found.");

        if (proposal.Equipment.Count == 0)
        {
            throw new InvalidOperationException("The proposal has no calculated equipment. Calculate it before generating a PFD.");
        }

        ProjectDto? project = null;
        if (proposal.ProjectId.HasValue)
        {
            project = await _projects.GetByIdAsync(proposal.ProjectId.Value, cancellationToken);
        }

        var revision = await _drawings.GetNextRevisionNoAsync(proposalId, DrawingType.Pfd, cancellationToken);

        var model = EpcPfdBuilder.Build(proposal, project);
        model.RevisionNo = revision;

        var bytes = EpcPfdDxfWriter.Write(model, DateTime.UtcNow);

        var fileName = $"{SafeName(proposal.ProposalNo)}-PFD-R{revision}.dxf";
        string filePath;
        using (var stream = new MemoryStream(bytes))
        {
            filePath = await _storage.SaveAsync(ProposalFolderId(proposalId), fileName, stream, cancellationToken);
        }

        var record = new DrawingRecord
        {
            ProposalId = proposalId,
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
        await _drawings.SupersedePreviousAsync(proposalId, DrawingType.Pfd, record.Id, cancellationToken);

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

    private static Guid ProposalFolderId(long proposalId)
    {
        var bytes = new byte[16];
        BitConverter.GetBytes(proposalId).CopyTo(bytes, 0);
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
        ProposalId = record.ProposalId,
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
