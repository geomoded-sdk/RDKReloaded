#include "rdk/discovery.h"

#include <algorithm>
#include <cctype>
#include <set>

namespace rdk {
namespace {

std::string normalize_path(const std::string& path) {
    std::string value;
    value.reserve(path.size());
    for (std::string::const_iterator it = path.begin(); it != path.end(); ++it) {
        const unsigned char ch = static_cast<unsigned char>(*it);
        value.push_back(*it == '\\' ? '/' : static_cast<char>(std::tolower(ch)));
    }
    return value;
}

std::string file_name(const std::string& path) {
    const std::string::size_type separator = path.find_last_of("\\/");
    return separator == std::string::npos ? path : path.substr(separator + 1);
}

bool file_selected(const std::string& file_path, const DiscoveryOptions& options) {
    if (options.scan_all_roots) return true;
    const std::string normalized_path = normalize_path(file_path);
    for (std::vector<std::string>::const_iterator it = options.configured_locations.begin(); it != options.configured_locations.end(); ++it) {
        const std::string location = normalize_path(*it);
        if (location.empty()) continue;
        if (normalized_path.size() >= location.size() && normalized_path.compare(0, location.size(), location) == 0 &&
            (normalized_path.size() == location.size() || location[location.size() - 1] == '/' || normalized_path[location.size()] == '/')) return true;
    }
    return false;
}

} // namespace

ScanReport DiscoveryService::scan(const IStorageProvider& storage, const DiscoveryOptions& options, ILibraryCache* cache, std::vector<LibraryEntry>* entries) const {
    ScanReport report = {0, 0, 0, 0, std::vector<std::string>()};
    if (!entries) {
        report.messages.push_back("No library output was supplied.");
        return report;
    }
    std::vector<LibraryEntry> discovered;
    std::set<std::string> ids;
    const std::vector<StorageRoot> roots = storage.roots();
    for (std::vector<StorageRoot>::const_iterator root = roots.begin(); root != roots.end(); ++root) {
        ++report.roots_scanned;
        std::vector<FileRecord> files;
        std::string error;
        if (!storage.enumerate_files(*root, &files, &error)) {
            report.messages.push_back(root->display_name + ": " + (error.empty() ? "enumeration failed" : error));
            continue;
        }
        for (std::vector<FileRecord>::const_iterator file = files.begin(); file != files.end(); ++file) {
            ++report.files_examined;
            if (!file_selected(file->path, options)) continue;
            if (!XexInspector::has_xex_extension(file->path)) continue;
            const XexInfo info = inspector_.inspect(storage, *file);
            if (info.state != XexState::ValidSignature) continue;
            ++report.executable_candidates;
            const std::string id = stable_id_for_path(file->path);
            if (!ids.insert(id).second) {
                ++report.duplicates_ignored;
                continue;
            }
            LibraryEntry entry;
            entry.stable_id = id;
            entry.source_path = file->path;
            entry.title = file_name(file->path);
            entry.kind = EntryKind::ExecutableCandidate;
            entry.executable = info;
            entry.favorite = false;
            entry.last_seen_utc = 0;
            discovered.push_back(entry);
        }
    }
    *entries = discovered;
    if (cache) {
        std::string error;
        if (!cache->save(discovered, &error)) report.messages.push_back("Library cache was not saved: " + error);
    }
    return report;
}

std::string DiscoveryService::stable_id_for_path(const std::string& path) {
    const std::string normalized = normalize_path(path);
    // FNV-1a gives a stable cache key; it is not a security or title identifier.
    uint64_t hash = 1469598103934665603ULL;
    for (std::string::const_iterator it = normalized.begin(); it != normalized.end(); ++it) {
        hash ^= static_cast<unsigned char>(*it);
        hash *= 1099511628211ULL;
    }
    static const char hex[] = "0123456789abcdef";
    std::string output(16, '0');
    for (int i = 15; i >= 0; --i) { output[static_cast<size_t>(i)] = hex[hash & 0x0fU]; hash >>= 4U; }
    return output;
}

} // namespace rdk
