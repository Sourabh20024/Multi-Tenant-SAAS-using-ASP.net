using FluentValidation;
using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Resident.Dtos;
using PGMS.Domain.Entities.Residents;
using PGMS.Domain.Enums;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Resident.Commands;

public sealed record UploadResidentDocumentCommand(
    Guid ResidentId,
    DocumentType DocumentType,
    string FileName,
    string FileUrl
) : IRequest<Result<ResidentDocumentDto>>;

public sealed class UploadResidentDocumentCommandValidator : AbstractValidator<UploadResidentDocumentCommand>
{
    public UploadResidentDocumentCommandValidator()
    {
        RuleFor(x => x.ResidentId).NotEmpty();
        RuleFor(x => x.DocumentType).IsInEnum();
        RuleFor(x => x.FileName).NotEmpty().MaximumLength(255);
        RuleFor(x => x.FileUrl).NotEmpty().MaximumLength(500);
    }
}

public sealed class UploadResidentDocumentCommandHandler(
    IResidentRepository residentRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<UploadResidentDocumentCommand, Result<ResidentDocumentDto>>
{
    public async Task<Result<ResidentDocumentDto>> Handle(UploadResidentDocumentCommand request, CancellationToken cancellationToken)
    {
        var resident = await residentRepository.GetWithDetailsAsync(request.ResidentId, cancellationToken);
        if (resident is null)
        {
            var existsGlobally = await residentRepository.GetByIdIgnoreFiltersAsync(request.ResidentId, cancellationToken);
            if (existsGlobally is not null)
                throw new PGMS.Shared.Exceptions.ForbiddenException("Access to this resident is forbidden.");

            return Result<ResidentDocumentDto>.Failure("Resident not found.");
        }

        resident.AddDocument(
            request.DocumentType,
            request.FileName,
            request.FileUrl);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var document = resident.Documents.Last();

        var dto = new ResidentDocumentDto(
            document.Id,
            document.DocumentType,
            document.FileName,
            document.FileUrl,
            document.VerificationStatus);

        return Result<ResidentDocumentDto>.Success(dto);
    }
}
