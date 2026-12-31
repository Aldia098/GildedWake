// SPDX-License-Identifier: AGPL-3.0-or-later
// Adapted 2026-12-31 from SirenBox CourseReader by Siren. See ../NOTICE.md.
namespace SirenBox.LeapOfFaith;
internal static class CourseIds
{
    public static bool Territory(uint zone) => zone is 792 or 899 or 1098;
    public static bool Contains(uint id) => id is (>= 600 and <= 608) or (>= 705 and <= 713) or (>= 927 and <= 935);
}
