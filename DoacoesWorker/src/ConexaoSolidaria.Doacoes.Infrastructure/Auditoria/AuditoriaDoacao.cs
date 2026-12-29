using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ConexaoSolidaria.Doacoes.Infrastructure.Auditoria;

public sealed class AuditoriaDoacao
{
    [BsonId, BsonGuidRepresentation(GuidRepresentation.Standard)]
    public Guid DoacaoId { get; init; }

    [BsonElement("campanhaId"), BsonGuidRepresentation(GuidRepresentation.Standard)]
    public Guid CampanhaId { get; init; }

    [BsonElement("doadorId"), BsonGuidRepresentation(GuidRepresentation.Standard)]
    public Guid DoadorId { get; init; }

    [BsonElement("valor"), BsonRepresentation(BsonType.Decimal128)]
    public decimal Valor { get; init; }

    [BsonElement("recebidaEm")]
    public DateTime RecebidaEm { get; init; }

    [BsonElement("processadaEm")]
    public DateTime ProcessadaEm { get; init; }
}
