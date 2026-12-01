#pragma once

#include <stdint.h>
#include <string>
#include <vector>

namespace rdk {

enum class EntryKind { ExecutableCandidate, Application, Game, Unknown };
enum class XexState { ValidSignature, Missing, Empty, Unrecognized, ReadError };
enum class LaunchState { Unsupported, Ready, Failed };

struct StorageRoot {
    std::string id;
    std::string display_name;
    std::string root_path;
    bool writable;
};

struct FileRecord {
    std::string path;
    uint64_t size_bytes;
};

struct XexInfo {
    XexState state;
    uint64_t size_bytes;
    std::string detail;
};

struct LibraryEntry {
    std::string stable_id;
    std::string source_path;
    std::string title;
    EntryKind kind;
    XexInfo executable;
    bool favorite;
    uint64_t last_seen_utc;
};

struct ScanReport {
    uint32_t roots_scanned;
    uint32_t files_examined;
    uint32_t executable_candidates;
    uint32_t duplicates_ignored;
    std::vector<std::string> messages;
};

} // namespace rdk
