using System;
using System.IO;

namespace TheLastGate.Characters;

// A .moa character file, the same format the current client saves: the login key, then the
// settings block with the character's name, description and a flag saying they still have to be
// sent to the server, then the login key's secret.
public sealed class CharacterRecord
{
    public const int SettingsSize = 584;
    public const int Size = SecretOffset + LoginKey.SecretSize;
    public const string NewAccountName = "New Account";

    // The server ignores a shorter one and makes up a name instead.
    public const int ShortestName = 4;

    // Files end here if they were saved before the login key had a secret.
    private const int SecretOffset = LoginKey.Size + SettingsSize;

    private const int CharacterNameLength = 80;
    private const int DescriptionOffset = 160;
    private const int DescriptionLength = 160;
    private const int ChangedOffset = 320;

    // The MyV2 client's settings block is shorter, but starts with the same name, reference, description and changed
    // fields; the rest is laid out differently.
    private const int MyV2SettingsSize = 480;
    private const int SharedSettingsLength = ChangedOffset + 1;

    private readonly byte[] bytes = new byte[Size];

    private CharacterRecord()
    {
    }

    public LoginKey Key
    {
        get => LoginKey.Parse(bytes) with
        {
            Secret = SecretBytes.ContainsAnyExcept((byte)0) ? Convert.ToHexString(SecretBytes) : "",
        };
        set
        {
            value.Write(bytes);
            SecretBytes.Clear();
            Convert.FromHexString(value.Secret).CopyTo(SecretBytes);
        }
    }

    public string CharacterName
    {
        get => NulTerminatedText.Read(SettingsField(0, CharacterNameLength));
        set => NulTerminatedText.Write(SettingsField(0, CharacterNameLength), value);
    }

    public string Description
    {
        get => NulTerminatedText.Read(SettingsField(DescriptionOffset, DescriptionLength));
        set => NulTerminatedText.Write(SettingsField(DescriptionOffset, DescriptionLength), value);
    }

    public bool Changed
    {
        get => bytes[LoginKey.Size + ChangedOffset] != 0;
        set => bytes[LoginKey.Size + ChangedOffset] = (byte)(value ? 1 : 0);
    }

    public bool SettingsRead { get; private set; }

    private Span<byte> SecretBytes => bytes.AsSpan(SecretOffset, LoginKey.SecretSize);

    public Span<byte> SettingsBlock => bytes.AsSpan(LoginKey.Size, SettingsSize);

    public static CharacterRecord CreateNew()
    {
        var record = new CharacterRecord();
        record.StartNewAccount();
        return record;
    }

    // A file that isn't exactly one record long keeps only its key (and a MyV2 file its shared settings fields), and
    // its settings count as unread.
    public static CharacterRecord Read(string filePath)
    {
        var fileBytes = File.ReadAllBytes(filePath);
        if (fileBytes.Length < LoginKey.Size)
        {
            throw new InvalidDataException($"{Path.GetFileName(filePath)} is too short to be a character file.");
        }

        var record = new CharacterRecord();
        if (fileBytes.Length is Size or SecretOffset)
        {
            fileBytes.CopyTo(record.bytes, 0);
            record.SettingsRead = true;
        }
        else if (fileBytes.Length == LoginKey.Size + MyV2SettingsSize)
        {
            fileBytes.AsSpan(0, LoginKey.Size + SharedSettingsLength).CopyTo(record.bytes);
        }
        else if (fileBytes.Length == LoginKey.Size + MyV2SettingsSize + LoginKey.SecretSize)
        {
            // The MyV2 Editor's files: the same short settings block, then the secret.
            fileBytes.AsSpan(0, LoginKey.Size + SharedSettingsLength).CopyTo(record.bytes);
            fileBytes.AsSpan(LoginKey.Size + MyV2SettingsSize).CopyTo(record.SecretBytes);
        }
        else
        {
            fileBytes.AsSpan(0, LoginKey.Size).CopyTo(record.bytes);
        }

        return record;
    }

    public void Write(string filePath)
    {
        var folder = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(folder))
        {
            Directory.CreateDirectory(folder);
        }

        File.WriteAllBytes(filePath, bytes);
    }

    // Forgets the account so the next login creates a new character, keeping the description
    // and settings.
    public void StartNewAccount()
    {
        Key = new LoginKey(0, 0, 0, NewAccountName, 0);
        CharacterName = "";
        Changed = true;
    }

    private Span<byte> SettingsField(int offset, int length) => bytes.AsSpan(LoginKey.Size + offset, length);
}
