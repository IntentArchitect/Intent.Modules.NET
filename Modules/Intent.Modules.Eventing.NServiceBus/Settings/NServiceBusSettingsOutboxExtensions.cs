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
        /// persistences the module can configure the outbox on). Everything outbox-related (the
        /// <c>EnableOutbox()</c> call, the message bus flush behaviour, the transport's
        /// <c>TransportTransactionMode</c>) keys off this, never off the checkbox alone.
        /// </summary>
        public static bool IsTransactionalOutboxEnabled(this NServiceBusSettings settings)
        {
            var persistence = settings.Persistence();
            return settings.EnableOutbox() && (persistence.IsSqlPersistence() || persistence.IsNhibernate());
        }
    }
}
