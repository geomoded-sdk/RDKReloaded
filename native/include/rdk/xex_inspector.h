#pragma once

#include "rdk/storage.h"

namespace rdk {

class XexInspector {
public:
    XexInfo inspect(const IStorageProvider& storage, const FileRecord& file) const;
    static bool has_xex_extension(const std::string& path);
};

} // namespace rdk
