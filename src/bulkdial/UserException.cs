using System;

namespace bulkdial
{
    /// <summary>A problem the user can fix. The message is shown as it is.</summary>
    internal sealed class UserException : Exception
    {
        public UserException(string message) : base(message) { }
    }
}
