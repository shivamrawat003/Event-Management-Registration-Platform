namespace EventPlatform.Web.Models.Entities;

public enum EventStatus { Draft, Published, Cancelled }

public enum EventMode { Offline, Online }

public enum LandingTemplate { Classic, Split }

public enum ButtonStyle { Rounded, Pill, Square }

public enum SectionType { About, Schedule, Speakers, Sponsors, Venue, Faq, Contact, Gallery, Text }

public enum FieldType { ShortText, LongText, Email, Phone, Number, Dropdown, Radio, Checkbox, Date, File }

/// <summary>Fields the platform itself needs; their answers are also copied onto the Registration row.</summary>
public enum SystemField { None, FullName, Email, Phone }
