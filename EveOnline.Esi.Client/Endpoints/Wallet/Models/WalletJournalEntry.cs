using System.Text.Json.Serialization;
using EveOnline.Esi.Core.Ids;

namespace EveOnline.Esi.Client.Endpoints.Wallet.Models;

public class WalletJournalEntry
{
    /// <summary>
    /// Unique journal reference ID
    /// </summary>
    [JsonPropertyName("id")]
    public WalletJournalId Id { get; set; }
    
    /// <summary>
    /// The amount of ISK given or taken from the wallet as a result of the given transaction. Positive when ISK is deposited into the wallet and negative when ISK is withdrawn
    /// </summary>
    [JsonPropertyName("amount")]
    public double Amount { get; set; }

    /// <summary>
    /// Wallet balance after transaction occurred
    /// </summary>
    [JsonPropertyName("balance")]
    public double Balance { get; set; }

    /// <summary>
    /// An ID that gives extra context to the particular transaction. Because of legacy reasons the context is completely different per ref_type and means different things. It is also possible to not have a context_id
    /// </summary>
    [JsonPropertyName("context_id")]
    public WalletJournalContextId ContextId { get; set; }

    /// <summary>
    /// The type of the given context_id if present
    /// </summary>
    [JsonPropertyName("context_id_type")]
    public ContextIdType ContextIdType { get; set; }

    /// <summary>
    /// Date and time of transaction
    /// </summary>
    [JsonPropertyName("date")]
    public DateTime DateOfTransaction { get; set; }
    
    /// <summary>
    /// The reason for the transaction, mirrors what is seen in the client
    /// </summary>
    [JsonPropertyName("description")]
    public string Description { get; set; }

    /// <summary>
    /// The id of the first party involved in the transaction. This attribute has no consistency and is different or non existant for particular ref_types. The description attribute will help make sense of what this attribute means. For more info about the given ID it can be dropped into the /universe/names/ ESI route to determine its type and name
    /// </summary>
    [JsonPropertyName("first_party_id")]
    public long? FirstPartyId { get; set; }

    /// <summary>
    /// The transaction type for the given. transaction. Different transaction types will populate different attributes.
    /// </summary>
    [JsonPropertyName("ref_type")]
    public ReferenceType ReferenceType { get; set; }

    /// <summary>
    /// The id of the second party involved in the transaction. This attribute has no consistency and is different or non existant for particular ref_types. The description attribute will help make sense of what this attribute means. For more info about the given ID it can be dropped into the /universe/names/ ESI route to determine its type and name
    /// </summary>
    [JsonPropertyName("second_party_id")]
    public long SecondPartyId { get; set; }

    /// <summary>
    /// Tax amount received. Only applies to tax related transactions
    /// </summary>
    [JsonPropertyName("tax")]
    public double Tax { get; set; }

    /// <summary>
    /// The corporation ID receiving any tax paid. Only applies to tax related transactions
    /// </summary>
    [JsonPropertyName("tax_receiver_id")]
    public CorporationId? TaxReceiverId { get; set; }
}