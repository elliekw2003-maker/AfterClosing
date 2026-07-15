using System;

namespace AfterClosing.Gameplay.Interaction
{
    public readonly struct InteractionPrompt : IEquatable<InteractionPrompt>
    {
        public InteractionPrompt(string message, string controlHint = "E")
        {
            Message = message ?? string.Empty;
            ControlHint = controlHint ?? string.Empty;
        }

        public string Message { get; }

        public string ControlHint { get; }

        public bool IsVisible => !string.IsNullOrWhiteSpace(Message);

        public string DisplayText => string.IsNullOrWhiteSpace(ControlHint)
            ? Message
            : "[" + ControlHint + "] " + Message;

        public bool Equals(InteractionPrompt other)
        {
            return string.Equals(Message, other.Message, StringComparison.Ordinal) &&
                string.Equals(ControlHint, other.ControlHint, StringComparison.Ordinal);
        }

        public override bool Equals(object obj)
        {
            return obj is InteractionPrompt other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return ((Message != null ? Message.GetHashCode() : 0) * 397) ^
                    (ControlHint != null ? ControlHint.GetHashCode() : 0);
            }
        }

        public static bool operator ==(InteractionPrompt left, InteractionPrompt right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(InteractionPrompt left, InteractionPrompt right)
        {
            return !left.Equals(right);
        }
    }
}
