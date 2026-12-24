namespace Mercurialz
{
    public enum TraitColor { Red, Orange, Yellow, Green, Blue, Purple, Pink, White, Black }
    public enum Accessory { None, CatEars, WizardHat, Headphones, Glasses, Backpack, Scarf, Cape, Camera }
    public enum Outfit { Shirt, Dress, Armor, Robe, RescueVest, Officer }
    public enum Expression { Normal, Happy, Panic, Angry, Smug, Sad }
    public enum CharacterPose { Locomotion, Surrender, Stumble, Photo, Cheer, Sad, Talk, Type, Sneak, Showoff }

    public enum ZoneId { Registration, Parking, Security, Merch, ArtistAlley, FoodCourt, Photo, Stage, Gaming }

    public enum IncidentCategory
    {
        UnsolicitedMessages, UnauthorizedPhotography, Stalking, InappropriateContact,
        FakeAccounts, FalseAccusation, ConventionDisruption
    }

    public enum EvidenceType { ChatLog, CensoredImage, CctvStill, WitnessStatement, DroppedItem, AccountRecord }
    public enum TraitKind { None, Hair, Top, Accessory }
    public enum MissionPhase { Setup, Report, Investigate, Confront, Chase, Submit, Finished }
    public enum MissionModifier { None, RushHour, WaxedFloor, CartFrenzy, CaffeinatedSuspect }
    public enum MissionRank { S, A, B, C, D }

    public enum SuspectState
    {
        Idle, Wander, Interact, Suspicious, Alert, Flee, Hide, Surrender, Intercepted, CaseCompleted
    }

    public enum SuspectAbilityType { None, AccountSwitch, CrowdCamouflage, ConventionShortcut }
    public enum AbilityType { SprintBurst, StopShout, CallBackup, EvidenceSense, FirmGrip, Lawyer }
    public enum UpgradeType { Stamina, Speed, Dash }

    public enum Sfx
    {
        Click, Notify, Pickup, Step, Dash, Bump, NearMiss, Whistle, Shout, Puff, Shutter, Door,
        Success, Fail, Coin, Intercept, Alert, Unlock, Babble
    }

    public enum MusicTrack { None, Menu, Convention, Chase }
}
