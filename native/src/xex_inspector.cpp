#include "rdk/xex_inspector.h"

#include <algorithm>
#include <cctype>

namespace rdk {

XexInfo XexInspector::inspect(const IStorageProvider& storage, const FileRecord& file) const {
    if (file.size_bytes == 0) return XexInfo{XexState::Empty, 0, "File is empty."};
    uint8_t header[4] = {0, 0, 0, 0};
    size_t bytes_read = 0;
    std::string error;
    if (!storage.read_prefix(file.path, header, sizeof(header), &bytes_read, &error)) {
        return XexInfo{XexState::ReadError, file.size_bytes, error.empty() ? "Unable to read executable prefix." : error};
    }
    if (bytes_read < sizeof(header)) return XexInfo{XexState::Unrecognized, file.size_bytes, "File is too short for an XEX2 signature."};
    if (header[0] == 'X' && header[1] == 'E' && header[2] == 'X' && header[3] == '2') {
        return XexInfo{XexState::ValidSignature, file.size_bytes, "XEX2 signature recognized; internal structures were not parsed."};
    }
    return XexInfo{XexState::Unrecognized, file.size_bytes, "Candidate does not expose an XEX2 signature."};
}

bool XexInspector::has_xex_extension(const std::string& path) {
    const std::string suffix = ".xex";
    if (path.size() < suffix.size()) return false;
    for (size_t i = 0; i < suffix.size(); ++i) {
        const unsigned char value = static_cast<unsigned char>(path[path.size() - suffix.size() + i]);
        if (std::tolower(value) != suffix[i]) return false;
    }
    return true;
}

} // namespace rdk
