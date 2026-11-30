using CarbonIT.Helpdesk.Application.Conversations;

namespace CarbonIT.Helpdesk.Api.Conversations;

public static class ConversationEndpoints
{
    public static void MapConversationEndpoints(this WebApplication app)
    {
        app.MapPost("/api/conversations", async (OpenConversationRequest request, OpenConversation command, CancellationToken cancellationToken) =>
        {
            var result = await command.HandleAsync(request.Name, request.Company, request.Phone, request.Email, cancellationToken);
            return result switch
            {
                OpenConversationResult.Opened opened => Results.Created(
                    $"/api/conversations/{opened.Id}",
                    new ConversationResponse(opened.Id, opened.Name, opened.Company, opened.Phone, opened.Email, opened.OpenedAt, [])),
                _ => Results.BadRequest(new ErrorResponse("Ad, firma, telefon ve e-posta gerekli.")),
            };
        });

        app.MapGet("/api/conversations/{id:guid}", async (Guid id, GetConversation query, CancellationToken cancellationToken) =>
        {
            var conversation = await query.HandleAsync(id, cancellationToken);
            return conversation is null
                ? Results.NotFound(new ErrorResponse("Konuşma bulunamadı."))
                : Results.Ok(ToResponse(conversation));
        });

        app.MapPost("/api/conversations/{id:guid}/questions", async (Guid id, AskQuestionRequest request, AskQuestion command, CancellationToken cancellationToken) =>
        {
            var result = await command.HandleAsync(id, request.Text, cancellationToken);
            return result switch
            {
                AskQuestionResult.Saved saved => Results.Created(
                    $"/api/conversations/{id}/questions/{saved.Id}",
                    new QuestionResponse(
                        saved.Id,
                        saved.Name,
                        saved.Text,
                        saved.AskedAt,
                        saved.Topic,
                        saved.Scope,
                        saved.Answer,
                        saved.Sources.Select(source => new SourceResponse(source.Code, source.Title)).ToArray(),
                        null,
                        null)),
                AskQuestionResult.ConversationNotFound => Results.NotFound(new ErrorResponse("Konuşma bulunamadı.")),
                _ => Results.BadRequest(new ErrorResponse("Soru metni gerekli.")),
            };
        });

        app.MapPost("/api/conversations/{id:guid}/questions/{questionId:guid}/reaction", async (
            Guid id,
            Guid questionId,
            ReactionRequest request,
            RateAnswer command,
            CancellationToken cancellationToken) =>
        {
            var result = await command.HandleAsync(id, questionId, request.Mark, request.Reason, cancellationToken);
            return result switch
            {
                RateAnswerResult.Saved saved => Results.Ok(new ReactionResponse(saved.Id, saved.Mark, saved.Reason)),
                RateAnswerResult.NotFound => Results.NotFound(new ErrorResponse("Soru bulunamadı.")),
                _ => Results.BadRequest(new ErrorResponse("İşaret kabul edilmedi.")),
            };
        });
    }

    private static ConversationResponse ToResponse(ConversationDetails conversation)
    {
        var questions = conversation.Questions
            .Select(question => new QuestionResponse(
                question.Id,
                question.Name,
                question.Text,
                question.AskedAt,
                question.Topic,
                question.Scope,
                question.Answer,
                question.Sources.Select(source => new SourceResponse(source.Code, source.Title)).ToArray(),
                question.Mark,
                question.Reason))
            .ToArray();

        return new ConversationResponse(
            conversation.Id,
            conversation.Name,
            conversation.Company,
            conversation.Phone,
            conversation.Email,
            conversation.OpenedAt,
            questions);
    }
}

public sealed record OpenConversationRequest(string? Name, string? Company, string? Phone, string? Email);

public sealed record AskQuestionRequest(string? Text);

public sealed record ReactionRequest(string? Mark, string? Reason);

public sealed record ReactionResponse(Guid Id, string Mark, string? Reason);

public sealed record ErrorResponse(string Error);

public sealed record ConversationResponse(
    Guid Id,
    string Name,
    string Company,
    string Phone,
    string Email,
    DateTimeOffset OpenedAt,
    IReadOnlyList<QuestionResponse> Questions);

public sealed record SourceResponse(string Code, string Title);

public sealed record QuestionResponse(
    Guid Id,
    string Name,
    string Text,
    DateTimeOffset AskedAt,
    string? Topic,
    string? Scope,
    string? Answer,
    IReadOnlyList<SourceResponse> Sources,
    string? Mark,
    string? Reason);
