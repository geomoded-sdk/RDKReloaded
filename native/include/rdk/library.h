#pragma once

#include "rdk/types.h"

namespace rdk {

class ILibraryCache {
public:
    virtual ~ILibraryCache() {}
    virtual std::vector<LibraryEntry> load() const = 0;
    virtual bool save(const std::vector<LibraryEntry>& entries, std::string* error) = 0;
};

class InMemoryLibraryCache : public ILibraryCache {
public:
    std::vector<LibraryEntry> load() const override;
    bool save(const std::vector<LibraryEntry>& entries, std::string* error) override;
private:
    std::vector<LibraryEntry> entries_;
};

} // namespace rdk
