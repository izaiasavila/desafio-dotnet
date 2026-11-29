using FiscalDocuments.Application.IntegrationEvents;

using MediatR;

namespace FiscalDocuments.Application.Commands;

public sealed record AddToDailySummaryCommand(DocumentReceived Event) : IRequest;
