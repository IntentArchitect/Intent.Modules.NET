namespace Intent.Modules.Eventing.NServiceBus.Settings
{
    /// <summary>
    /// Hand-written (not generated) helpers over the generated <see cref="NServiceBusSettings"/>.
    /// </summary>
    public static class NServiceBusSettingsOutboxExtensions
    {
        /// <summary>
        /// The one rule for "this application gets NServiceBus's transactional outbox": the
        /// <c>Enable Outbox</c> setting is on AND the persistence is SQL Persistence or NHibernate (the only
        /// persistences the module can configure the outbox on). The message bus flush behaviour, the
        /// interop extension and the Azure Service Bus and SQL Server <c>TransportTransactionMode</c> key off
        /// this. The Learning transport keeps keying off the checkbox alone, so its existing output is unchanged.
        /// </summary>
        public static bool IsTransactionalOutboxEnabled(this NServiceBusSettings settings)
        {
            var persistence = settings.Persistence();
            return settings.EnableOutbox() && (persistence.IsSqlPersistence() || persistence.IsNhibernate());
        }
    }
}
