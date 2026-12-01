#pragma once

#include <stddef.h>

#include "rdk/types.h"

namespace rdk {

class IStorageProvider {
public:
    virtual ~IStorageProvider() {}
    virtual std::vector<StorageRoot> roots() const = 0;
    virtual bool enumerate_files(const StorageRoot& root, std::vector<FileRecord>* files, std::string* error) const = 0;
    virtual bool read_prefix(const std::string& path, uint8_t* buffer, size_t capacity, size_t* bytes_read, std::string* error) const = 0;
};

class IStorageConfiguration {
public:
    virtual ~IStorageConfiguration() {}
    virtual std::vector<std::string> scan_locations() const = 0;
};

// Mutating operations remain target-adapter controlled. Dashboard code must surface failures and never treat a request as complete before the adapter confirms it.
class IStorageFileManager {
public:
    virtual ~IStorageFileManager() {}
    virtual bool copy(const std::string& source, const std::string& destination, std::string* error) = 0;
    virtual bool move(const std::string& source, const std::string& destination, std::string* error) = 0;
    virtual bool remove_file(const std::string& path, std::string* error) = 0;
};

} // namespace rdk
